using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Hosting;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace AspxMvc.GestionTributaria
{
    public sealed class ContratoReclamoRentaDatosDto
    {
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public string ServicioNombre { get; set; }
        public bool EsEmpresa { get; set; }
        public bool VentaYaRegistrada { get; set; }
        public string RazonSocial { get; set; }
        public string NumeroIdentificacion { get; set; }
        public string RepresentanteLegal { get; set; }
        public string CedulaRepresentante { get; set; }
        public string ActividadEconomica { get; set; }
        public string CorreoCliente { get; set; }
        public int VendedorUsuarioId { get; set; }
        public string VendedorNombre { get; set; }
        public string CorreoAsesor { get; set; }
        public string EjercicioFiscal { get; set; }
        public decimal ValorRecuperable { get; set; }
        public decimal PorcentajeTarifa { get; set; }
        public decimal DescuentoPorcentaje { get; set; }
        public decimal CargoExtra { get; set; }
        public decimal PorcentajeIva { get; set; }
        public decimal HonorariosBase { get; set; }
        public decimal HonorariosIva { get; set; }
        public decimal HonorariosTotal { get; set; }
        public string CondicionPago { get; set; }
        public bool TieneAnticipo { get; set; }
        public decimal PorcentajeAnticipo { get; set; }
        public decimal ValorAnticipo { get; set; }
        public decimal SaldoRestante { get; set; }
        public DateTime FechaGeneracion { get; set; }
        public string FechaGeneracionTexto { get; set; }
        public int Version { get; set; }
        public bool ConsultaSriExitosa { get; set; }
        public bool UsoRespaldoCrm { get; set; }
        public string MensajeConsultaSri { get; set; }
        public string EstadoContribuyenteSri { get; set; }
        public string TipoContribuyenteSri { get; set; }
        public string RegimenSri { get; set; }
        public string ObligadoContabilidadSri { get; set; }
        public string OrigenRazonSocial { get; set; }
        public string OrigenActividadEconomica { get; set; }
        public string OrigenRepresentanteLegal { get; set; }
    }

    public static class ContratoServiciosReclamoRentaService
    {
        public const string TipoAtencionContratoGenerado = ContratoServiciosRetencionIvaService.TipoAtencionContratoGenerado;
        public const string TipoAtencionContratoFirmado = ContratoServiciosRetencionIvaService.TipoAtencionContratoFirmado;
        public const string PlantillaRelativa = "~/baseFormato/Contrato Madre - Renta.docx";
        public const string CarpetaCliente360Virtual = "~/Uploads/Xperticia360";
        public const int TamanoMaximoBytes = DocumentoFirmadoClienteService.TamanoMaximoBytes;

        private static readonly string[] ExtensionesFirmadoPermitidas = { ".pdf", ".jpg", ".jpeg", ".png", ".webp" };

        private static string CadenaConexion
        {
            get
            {
                var cfg = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                if (cfg == null || string.IsNullOrWhiteSpace(cfg.ConnectionString))
                    throw new InvalidOperationException("No se encontró la cadena de conexión DB_9AE444_facturacionAvConnectionString.");
                return cfg.ConnectionString;
            }
        }

        public static bool EsServicioAplicable(int servicioId)
        {
            return OrdenesDevolucionesService.EsServicioReclamoRentaId(servicioId);
        }

        public static bool EsServicioVentaReclamoRenta(int ventaId)
        {
            if (ventaId <= 0) return false;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    SELECT TOP 1 ISNULL(idServicio, 0)
                    FROM dbo.GTCLIENTESSERVICIOS
                    WHERE sec = @ventaId
                      AND ISNULL(estadoEliminado, 'NO') <> 'SI'
                      AND ISNULL(estado, '') NOT IN ('ELIMINADO', 'COTIZACION');", cn))
                {
                    cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                    object val = cmd.ExecuteScalar();
                    if (val == null || val == DBNull.Value) return false;
                    return EsServicioAplicable(Convert.ToInt32(val));
                }
            }
        }

        public static string ResolverRutaPlantilla()
        {
            string ruta = HostingEnvironment.MapPath(PlantillaRelativa);
            if (string.IsNullOrWhiteSpace(ruta) || !File.Exists(ruta))
                ruta = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "baseFormato", "Contrato Madre - Renta.docx");
            if (!File.Exists(ruta))
                ruta = Path.Combine(Environment.CurrentDirectory, "baseFormato", "Contrato Madre - Renta.docx");
            if (!File.Exists(ruta))
                throw new FileNotFoundException("No se encontró la plantilla oficial 'Contrato Madre - Renta.docx' en baseFormato.", ruta);
            return ruta;
        }

        public static ResumenDocumentacionContractualDto ObtenerResumenDocumentacion(int ventaId, int usuarioEnlace = 0)
        {
            if (ventaId <= 0) return new ResumenDocumentacionContractualDto();
            return new ResumenDocumentacionContractualDto
            {
                ContratoGenerado = ObtenerUltimoContratoGenerado(ventaId, usuarioEnlace),
                ContratoFirmado = ObtenerUltimoContratoFirmado(ventaId, usuarioEnlace)
            };
        }

        public static ContratoAlmacenadoDto ObtenerUltimoContratoGenerado(int ventaId, int usuarioEnlace = 0)
        {
            return ObtenerUltimoPorTipo(ventaId, TipoAtencionContratoGenerado, usuarioEnlace);
        }

        public static ContratoAlmacenadoDto ObtenerUltimoContratoFirmado(int ventaId, int usuarioEnlace = 0)
        {
            return ObtenerUltimoPorTipo(ventaId, TipoAtencionContratoFirmado, usuarioEnlace);
        }

        public static ContratoReclamoRentaDatosDto ObtenerDatosContrato(int ventaId, int usuarioId, ContratoParametrosGeneracionInput param = null)
        {
            return ObtenerDatosContrato(ventaId, usuarioId, param, false, null);
        }

        internal static ContratoReclamoRentaDatosDto ObtenerDatosContrato(
            int ventaId,
            int usuarioId,
            ContratoParametrosGeneracionInput param,
            bool forzarReconsultaSri,
            Func<string, DatosContribuyenteSriDto> proveedorSriOverride)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (usuarioId > 0)
                {
                    ValidarAccesoUsuario(cn, usuarioId);
                }

                string servicioNombre, razonSocial, identificacion, repLegal, idRep, actContrib, actEcon;
                string correoPri, correoOfi, estadoOrden, etapa, aceptacion, estadoVenta;
                string anio, anioHasta, descuentoTexto, condVenta;
                int ordenId, clienteId, servicioId, cliVendId, vtaVendId, vtaEjecId, vtaUserId;
                decimal valorRecuperableOrd, valorReclamoVenta, tasaVenta, cargoExtraVenta, ivaVenta, totalVenta, anticipoVenta;
                bool vendido;
                DateTime? fDesdeOrd, fHastaOrd;

                LeerRegistroBaseVentaContrato(
                    cn,
                    ventaId,
                    out ordenId,
                    out clienteId,
                    out servicioId,
                    out servicioNombre,
                    out razonSocial,
                    out identificacion,
                    out repLegal,
                    out idRep,
                    out actContrib,
                    out actEcon,
                    out correoPri,
                    out correoOfi,
                    out cliVendId,
                    out vtaVendId,
                    out vtaEjecId,
                    out vtaUserId,
                    out estadoOrden,
                    out etapa,
                    out aceptacion,
                    out estadoVenta,
                    out valorRecuperableOrd,
                    out valorReclamoVenta,
                    out fDesdeOrd,
                    out fHastaOrd,
                    out anio,
                    out anioHasta,
                    out vendido,
                    out tasaVenta,
                    out descuentoTexto,
                    out cargoExtraVenta,
                    out ivaVenta,
                    out condVenta,
                    out totalVenta,
                    out anticipoVenta);

                if (estadoOrden == "CANCELAR")
                    throw new InvalidOperationException("No se puede generar el contrato para una orden cancelada.");
                if (ordenId > 0 && aceptacion != "ACEPTADA" && !vendido && estadoOrden != "PROCESAR" && estadoOrden != "FINALIZADO")
                    throw new InvalidOperationException("El preanálisis debe estar aceptado por el cliente antes de generar el contrato.");

                bool esEmpresa = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;

                string origRazon, origAct, origRep;
                DatosContribuyenteSriDto sriDto;
                VerificacionSriContratoDto verif = CombinarDatosClienteSriYCrm(
                    ventaId,
                    clienteId,
                    servicioId,
                    esEmpresa,
                    identificacion,
                    razonSocial,
                    repLegal,
                    idRep,
                    actContrib,
                    actEcon,
                    ResolverCorreoCliente(cn, clienteId, servicioId, correoPri, correoOfi),
                    forzarReconsultaSri,
                    proveedorSriOverride,
                    out sriDto,
                    out origRazon,
                    out origAct,
                    out origRep);

                if (!verif.DatosMinimosCompletos)
                    throw new InvalidOperationException(verif.MensajeValidacionContrato);

                razonSocial = verif.RazonSocialCombinada;
                repLegal = verif.RepresentanteLegalCombinado;
                idRep = verif.CedulaRepresentanteCombinada;
                string actividad = verif.ActividadEconomicaCombinada;

                string correoCliente = verif.CorreoCliente;
                if (string.IsNullOrWhiteSpace(correoCliente))
                    throw new InvalidOperationException("El cliente seleccionado no tiene un correo electrónico registrado con formato válido en el CRM. Complete el correo del cliente antes de generar el contrato.");

                string ejercicioFiscal = ResolverEjercicioFiscal(anio, fDesdeOrd, fHastaOrd, anioHasta, param != null ? param.EjercicioFiscal : null);
                if (string.IsNullOrWhiteSpace(ejercicioFiscal))
                    throw new InvalidOperationException("La venta no tiene un ejercicio fiscal válido registrado. Verifique el año fiscal del Reclamo de Renta antes de generar el contrato.");

                decimal valorRecuperable = valorRecuperableOrd > 0m ? valorRecuperableOrd : valorReclamoVenta;
                if (valorRecuperable <= 0m)
                    throw new InvalidOperationException("No se ha confirmado un valor recuperable mayor a cero para esta orden de Reclamo de Renta.");

                decimal tarifaDefinitiva = ResolverTarifaReclamoRenta(ventaId, servicioId, estadoOrden, valorRecuperable, tasaVenta, vendido, param);
                if (tarifaDefinitiva <= 0m || tarifaDefinitiva > 100m)
                    throw new InvalidOperationException("No se pudo determinar la tarifa de honorarios aplicable para el Reclamo de Renta.");

                int candidatoAsesorId = vtaVendId > 0 ? vtaVendId : (cliVendId > 0 ? cliVendId : (vtaEjecId > 0 ? vtaEjecId : (vtaUserId > 0 ? vtaUserId : usuarioId)));
                int asesorId;
                string asesorNombre, correoAsesor;
                ResolverAsesorYCorreo(cn, candidatoAsesorId, usuarioId, out asesorId, out asesorNombre, out correoAsesor);

                decimal descuentoPct = 0m;
                decimal cargoExtra = cargoExtraVenta;
                decimal ivaPct = ivaVenta > 0m ? ivaVenta : 15m;
                if (!vendido && param != null)
                {
                    if (param.DescuentoPorcentaje.HasValue && param.DescuentoPorcentaje.Value >= 0m && param.DescuentoPorcentaje.Value <= 100m)
                        descuentoPct = param.DescuentoPorcentaje.Value;
                    if (param.CargoExtra.HasValue && param.CargoExtra.Value >= 0m)
                        cargoExtra = param.CargoExtra.Value;
                    if (param.PorcentajeIva.HasValue && param.PorcentajeIva.Value > 0m)
                        ivaPct = param.PorcentajeIva.Value;
                }
                else
                {
                    decimal parsedDesc;
                    if (decimal.TryParse(descuentoTexto.Replace(",", "."), NumberStyles.Number, CultureInfo.InvariantCulture, out parsedDesc) && parsedDesc >= 0m)
                        descuentoPct = parsedDesc;
                }

                var resumenEcon = OrdenesDevolucionesGestionService.CalcularResumenDevolucion(
                    valorRecuperable, tarifaDefinitiva, descuentoPct, cargoExtra, ivaPct);
                decimal honBase = resumenEcon.PrecioBase;
                decimal honIva = resumenEcon.ValorIva;
                decimal honTotal = (vendido && totalVenta > 0m) ? totalVenta : resumenEcon.Total;

                string condicion = (param != null && (param.CondicionPago == "1" || param.CondicionPago == "2"))
                    ? param.CondicionPago
                    : (condVenta == "2" ? "2" : "1");
                if (vendido && (condVenta == "1" || condVenta == "2"))
                    condicion = condVenta;

                bool tieneAnticipo = condicion == "2";
                decimal pctAnticipo = 0m;
                decimal valAnticipo = 0m;
                decimal saldoRestante = honTotal;

                if (tieneAnticipo)
                {
                    decimal montoPersistido = ObtenerMontoAnticipoPersistido(cn, ventaId, clienteId, anticipoVenta);
                    if (vendido && montoPersistido > 0m)
                    {
                        valAnticipo = Math.Round(montoPersistido, 2, MidpointRounding.AwayFromZero);
                        if (valAnticipo > honTotal) valAnticipo = honTotal;
                        pctAnticipo = honTotal > 0m ? Math.Round(valAnticipo * 100m / honTotal, 2, MidpointRounding.AwayFromZero) : 0m;
                        saldoRestante = Math.Round(honTotal - valAnticipo, 2, MidpointRounding.AwayFromZero);
                    }
                    else if (param != null && param.PorcentajeAnticipo.HasValue && param.PorcentajeAnticipo.Value > 0m && param.PorcentajeAnticipo.Value <= 100m)
                    {
                        pctAnticipo = Math.Round(param.PorcentajeAnticipo.Value, 2, MidpointRounding.AwayFromZero);
                        valAnticipo = OrdenesDevolucionesGestionService.CalcularAnticipoPorPorcentaje(honTotal, pctAnticipo, out saldoRestante);
                    }
                    else if (param != null && param.MontoAnticipo.HasValue && param.MontoAnticipo.Value > 0m)
                    {
                        valAnticipo = Math.Round(param.MontoAnticipo.Value, 2, MidpointRounding.AwayFromZero);
                        if (valAnticipo > honTotal) valAnticipo = honTotal;
                        pctAnticipo = honTotal > 0m ? Math.Round(valAnticipo * 100m / honTotal, 2, MidpointRounding.AwayFromZero) : 0m;
                        saldoRestante = Math.Round(honTotal - valAnticipo, 2, MidpointRounding.AwayFromZero);
                    }
                    else if (montoPersistido > 0m)
                    {
                        valAnticipo = Math.Round(montoPersistido, 2, MidpointRounding.AwayFromZero);
                        if (valAnticipo > honTotal) valAnticipo = honTotal;
                        pctAnticipo = honTotal > 0m ? Math.Round(valAnticipo * 100m / honTotal, 2, MidpointRounding.AwayFromZero) : 0m;
                        saldoRestante = Math.Round(honTotal - valAnticipo, 2, MidpointRounding.AwayFromZero);
                    }
                    else
                    {
                        var previoGen = BuscarUltimoPorTipoEnConexion(cn, null, ventaId, TipoAtencionContratoGenerado);
                        if (previoGen != null && previoGen.PorcentajeAnticipo.HasValue && previoGen.PorcentajeAnticipo.Value > 0m)
                        {
                            pctAnticipo = previoGen.PorcentajeAnticipo.Value;
                            valAnticipo = OrdenesDevolucionesGestionService.CalcularAnticipoPorPorcentaje(honTotal, pctAnticipo, out saldoRestante);
                        }
                        else
                        {
                            throw new InvalidOperationException("Seleccione un porcentaje de anticipo válido mayor a 0% y hasta 100% para generar el contrato CON ANTICIPO.");
                        }
                    }
                }

                DateTime fechaGen = AutorizacionNegociacionPdfService.ObtenerFechaLocalEcuador();
                var culturaEs = CultureInfo.GetCultureInfo("es-EC");
                string fechaTexto = string.Format(culturaEs, "{0} de {1} de {2}",
                    fechaGen.Day,
                    culturaEs.TextInfo.ToLower(fechaGen.ToString("MMMM", culturaEs)),
                    fechaGen.Year);

                return new ContratoReclamoRentaDatosDto
                {
                    VentaId = ventaId,
                    OrdenId = ordenId,
                    ClienteId = clienteId,
                    ServicioId = servicioId,
                    ServicioNombre = servicioNombre,
                    EsEmpresa = esEmpresa,
                    VentaYaRegistrada = vendido,
                    RazonSocial = razonSocial,
                    NumeroIdentificacion = identificacion,
                    RepresentanteLegal = repLegal,
                    CedulaRepresentante = idRep,
                    ActividadEconomica = actividad,
                    CorreoCliente = correoCliente,
                    VendedorUsuarioId = asesorId,
                    VendedorNombre = asesorNombre,
                    CorreoAsesor = correoAsesor,
                    EjercicioFiscal = ejercicioFiscal,
                    ValorRecuperable = decimal.Round(valorRecuperable, 2, MidpointRounding.AwayFromZero),
                    PorcentajeTarifa = decimal.Round(tarifaDefinitiva, 2, MidpointRounding.AwayFromZero),
                    DescuentoPorcentaje = decimal.Round(descuentoPct, 2, MidpointRounding.AwayFromZero),
                    CargoExtra = decimal.Round(cargoExtra, 2, MidpointRounding.AwayFromZero),
                    PorcentajeIva = decimal.Round(ivaPct, 2, MidpointRounding.AwayFromZero),
                    HonorariosBase = decimal.Round(honBase, 2, MidpointRounding.AwayFromZero),
                    HonorariosIva = decimal.Round(honIva, 2, MidpointRounding.AwayFromZero),
                    HonorariosTotal = decimal.Round(honTotal, 2, MidpointRounding.AwayFromZero),
                    CondicionPago = condicion,
                    TieneAnticipo = tieneAnticipo,
                    PorcentajeAnticipo = pctAnticipo,
                    ValorAnticipo = valAnticipo,
                    SaldoRestante = saldoRestante,
                    FechaGeneracion = fechaGen,
                    FechaGeneracionTexto = fechaTexto,
                    Version = 1,
                    ConsultaSriExitosa = verif.ConsultaSriExitosa,
                    UsoRespaldoCrm = verif.UsoRespaldoCrm,
                    MensajeConsultaSri = verif.MensajeEstadoSri,
                    EstadoContribuyenteSri = verif.EstadoContribuyenteSri,
                    TipoContribuyenteSri = verif.TipoContribuyenteSri,
                    RegimenSri = verif.RegimenSri,
                    ObligadoContabilidadSri = verif.ObligadoContabilidadSri,
                    OrigenRazonSocial = origRazon,
                    OrigenActividadEconomica = origAct,
                    OrigenRepresentanteLegal = origRep
                };
            }
        }

        public static VerificacionSriContratoDto ObtenerVerificacionSriParaContrato(
            int ventaId, int usuarioId, bool forzarReconsulta = false)
        {
            return ObtenerVerificacionSriParaContrato(ventaId, usuarioId, forzarReconsulta, null);
        }

        internal static VerificacionSriContratoDto ObtenerVerificacionSriParaContrato(
            int ventaId,
            int usuarioId,
            bool forzarReconsulta,
            Func<string, DatosContribuyenteSriDto> proveedorSriOverride)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta no válido.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (usuarioId > 0)
                {
                    ValidarAccesoUsuario(cn, usuarioId);
                }

                string servicioNombre, razonSocial, identificacion, repLegal, idRep, actContrib, actEcon;
                string correoPri, correoOfi, estadoOrden, etapa, aceptacion, estadoVenta;
                string anio, anioHasta, descuentoTexto, condVenta;
                int ordenId, clienteId, servicioId, cliVendId, vtaVendId, vtaEjecId, vtaUserId;
                decimal valorRecuperableOrd, valorReclamoVenta, tasaVenta, cargoExtraVenta, ivaVenta, totalVenta, anticipoVenta;
                bool vendido;
                DateTime? fDesdeOrd, fHastaOrd;

                LeerRegistroBaseVentaContrato(
                    cn,
                    ventaId,
                    out ordenId,
                    out clienteId,
                    out servicioId,
                    out servicioNombre,
                    out razonSocial,
                    out identificacion,
                    out repLegal,
                    out idRep,
                    out actContrib,
                    out actEcon,
                    out correoPri,
                    out correoOfi,
                    out cliVendId,
                    out vtaVendId,
                    out vtaEjecId,
                    out vtaUserId,
                    out estadoOrden,
                    out etapa,
                    out aceptacion,
                    out estadoVenta,
                    out valorRecuperableOrd,
                    out valorReclamoVenta,
                    out fDesdeOrd,
                    out fHastaOrd,
                    out anio,
                    out anioHasta,
                    out vendido,
                    out tasaVenta,
                    out descuentoTexto,
                    out cargoExtraVenta,
                    out ivaVenta,
                    out condVenta,
                    out totalVenta,
                    out anticipoVenta);

                bool esEmpresa = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId;
                string origRazon, origAct, origRep;
                DatosContribuyenteSriDto sriDto;
                return CombinarDatosClienteSriYCrm(
                    ventaId,
                    clienteId,
                    servicioId,
                    esEmpresa,
                    identificacion,
                    razonSocial,
                    repLegal,
                    idRep,
                    actContrib,
                    actEcon,
                    ResolverCorreoCliente(cn, clienteId, servicioId, correoPri, correoOfi),
                    forzarReconsulta,
                    proveedorSriOverride,
                    out sriDto,
                    out origRazon,
                    out origAct,
                    out origRep);
            }
        }

        private static string ResolverEjercicioFiscal(string anioVenta, DateTime? fDesdeOrd, DateTime? fHastaOrd, string anioHastaVenta, string anioParam)
        {
            int y;
            if (!string.IsNullOrWhiteSpace(anioVenta) && int.TryParse(anioVenta.Trim(), out y) && y >= 2000 && y <= 2100)
                return y.ToString(CultureInfo.InvariantCulture);
            if (fDesdeOrd.HasValue && fDesdeOrd.Value.Year >= 2000 && fDesdeOrd.Value.Year <= 2100)
                return fDesdeOrd.Value.Year.ToString(CultureInfo.InvariantCulture);
            if (fHastaOrd.HasValue && fHastaOrd.Value.Year >= 2000 && fHastaOrd.Value.Year <= 2100)
                return fHastaOrd.Value.Year.ToString(CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(anioHastaVenta) && int.TryParse(anioHastaVenta.Trim(), out y) && y >= 2000 && y <= 2100)
                return y.ToString(CultureInfo.InvariantCulture);
            if (!string.IsNullOrWhiteSpace(anioParam) && int.TryParse(anioParam.Trim(), out y) && y >= 2000 && y <= 2100)
                return y.ToString(CultureInfo.InvariantCulture);
            return string.Empty;
        }

        private static decimal ResolverTarifaReclamoRenta(int ventaId, int servicioId, string estadoOrden,
            decimal valorRecuperable, decimal tasaVenta, bool vendido, ContratoParametrosGeneracionInput param)
        {
            bool ventaDefinitivaPendiente = !vendido && estadoOrden == OrdenesDevolucionesService.EstadoPreanalisis;
            if (ventaDefinitivaPendiente || (vendido && tasaVenta > 0m && tasaVenta <= 1m))
            {
                var estado = CambioTarifaAutorizacionService.ObtenerEstadoTarifaParaVenta(null, servicioId, ventaId, valorRecuperable);
                if (ventaDefinitivaPendiente)
                {
                    CambioTarifaAutorizacionService.ValidarSinBloqueoTarifario(estado);
                    return estado.TarifaAplicable;
                }
                if (estado.TieneTarifaAutorizada)
                    return tasaVenta;
            }

            if (!vendido && param != null && param.TasaPorcentaje.HasValue && param.TasaPorcentaje.Value > 0m && param.TasaPorcentaje.Value <= 100m)
                return OrdenesDevolucionesGestionService.NormalizarTasaCotizacion(param.TasaPorcentaje.Value);

            decimal tasaNormalizada = OrdenesDevolucionesGestionService.NormalizarTasaCotizacion(tasaVenta);
            if (tasaNormalizada > 0m && tasaNormalizada <= 100m)
                return tasaNormalizada;

            if (param != null && param.TasaPorcentaje.HasValue && param.TasaPorcentaje.Value > 0m && param.TasaPorcentaje.Value <= 100m)
                return OrdenesDevolucionesGestionService.NormalizarTasaCotizacion(param.TasaPorcentaje.Value);

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var servicio = db.GTSERVICIOS.FirstOrDefault(s => s.idServicio == servicioId);
                if (servicio != null)
                {
                    decimal tasaTabla = OrdenesDevolucionesGestionService.ObtenerTasaReclamoRenta(db, servicio, valorRecuperable);
                    if (tasaTabla > 0m && tasaTabla <= 100m)
                        return tasaTabla;
                }
            }
            return 10m;
        }

        private static void LeerRegistroBaseVentaContrato(
            SqlConnection cn,
            int ventaId,
            out int ordenId,
            out int clienteId,
            out int servicioId,
            out string servicioNombre,
            out string razonSocial,
            out string identificacion,
            out string repLegal,
            out string idRep,
            out string actContrib,
            out string actEcon,
            out string correoPri,
            out string correoOfi,
            out int cliVendId,
            out int vtaVendId,
            out int vtaEjecId,
            out int vtaUserId,
            out string estadoOrden,
            out string etapa,
            out string aceptacion,
            out string estadoVenta,
            out decimal valorRecuperableOrd,
            out decimal valorReclamoVenta,
            out DateTime? fDesdeOrd,
            out DateTime? fHastaOrd,
            out string anio,
            out string anioHasta,
            out bool vendido,
            out decimal tasaVenta,
            out string descuentoTexto,
            out decimal cargoExtraVenta,
            out decimal ivaVenta,
            out string condVenta,
            out decimal totalVenta,
            out decimal anticipoVenta)
        {
            const string sql = @"
                SELECT TOP 1
                    V.sec AS VentaId,
                    ISNULL(O.Id, 0) AS OrdenId,
                    V.idCliente AS ClienteId,
                    V.idServicio AS ServicioId,
                    ISNULL(S.descripcion, N'') AS ServicioNombre,
                    ISNULL(C.nombreRazonSocial, N'') AS RazonSocial,
                    ISNULL(C.numeroIdentificacion, N'') AS Identificacion,
                    ISNULL(C.representante, N'') AS RepresentanteLegal,
                    ISNULL(C.identificacionRep, N'') AS IdentificacionRep,
                    ISNULL(C.actividadContribuyente, N'') AS ActividadContribuyente,
                    ISNULL(C.actividadEconomica, N'') AS ActividadEconomica,
                    ISNULL(C.correo, N'') AS CorreoPrincipal,
                    ISNULL(C.emailOfi, N'') AS CorreoOficina,
                    ISNULL(C.idVendedor, 0) AS ClienteVendedorId,
                    ISNULL(V.idVendedor1, 0) AS VentaVendedorId,
                    ISNULL(V.idEjecutivoCuenta, 0) AS VentaEjecutivoId,
                    ISNULL(V.idUser, 0) AS VentaUsuarioId,
                    ISNULL(O.Estado, N'') AS EstadoOrden,
                    ISNULL(G.Etapa, N'') AS EtapaActual,
                    ISNULL(G.Aceptacion, N'') AS AceptacionActual,
                    ISNULL(V.estado, N'') AS EstadoVenta,
                    ISNULL(O.ValorRecuperable, 0) AS ValorRecuperableOrden,
                    ISNULL(V.valorReclamo, 0) AS ValorReclamoVenta,
                    O.FechaDesde,
                    O.FechaHasta,
                    ISNULL(V.anio, N'') AS Anio,
                    ISNULL(V.anioHasta, N'') AS AnioHasta,
                    ISNULL(V.vendido, 0) AS Vendido,
                    ISNULL(V.TasaDevolucion, 0) AS TasaVenta,
                    ISNULL(V.rebaja, N'') AS DescuentoTexto,
                    ISNULL(V.cargoExtra, 0) AS CargoExtra,
                    ISNULL(V.porcentajeIva, 15) AS PorcentajeIva,
                    ISNULL(V.condicionesPago, N'') AS CondicionesPago,
                    ISNULL(V.total, 0) AS TotalVenta,
                    ISNULL(V.anticipo, 0) AS AnticipoVenta
                FROM dbo.GTCLIENTESSERVICIOS V
                INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                LEFT JOIN dbo.GTOrdenDevolucionGestion G ON G.OrdenId = O.Id
                WHERE V.sec = @ventaId
                  AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                  AND ISNULL(V.estado, '') NOT IN ('ELIMINADO', 'COTIZACION');";

            using (var cmd = new SqlCommand(sql, cn))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read())
                        throw new InvalidOperationException("No existe una venta activa de Reclamo de Renta para la venta #" + ventaId + ".");

                    servicioId = Convert.ToInt32(rd["ServicioId"]);
                    if (!EsServicioAplicable(servicioId))
                        throw new InvalidOperationException("La generación de contrato de Reclamo de Renta aplica únicamente a los servicios 68 (Reclamo de Renta Empresas) y 69 (Reclamo de Renta Naturales).");

                    estadoOrden = Convert.ToString(rd["EstadoOrden"]).Trim().ToUpperInvariant();
                    etapa = Convert.ToString(rd["EtapaActual"]).Trim().ToUpperInvariant();
                    aceptacion = Convert.ToString(rd["AceptacionActual"]).Trim().ToUpperInvariant();
                    estadoVenta = Convert.ToString(rd["EstadoVenta"]).Trim().ToUpperInvariant();
                    ordenId = Convert.ToInt32(rd["OrdenId"]);
                    clienteId = Convert.ToInt32(rd["ClienteId"]);
                    servicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim();
                    razonSocial = Convert.ToString(rd["RazonSocial"]).Trim();
                    identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                    repLegal = Convert.ToString(rd["RepresentanteLegal"]).Trim();
                    idRep = Convert.ToString(rd["IdentificacionRep"]).Trim();
                    actContrib = Convert.ToString(rd["ActividadContribuyente"]).Trim();
                    actEcon = Convert.ToString(rd["ActividadEconomica"]).Trim();
                    correoPri = Convert.ToString(rd["CorreoPrincipal"]).Trim();
                    correoOfi = Convert.ToString(rd["CorreoOficina"]).Trim();
                    cliVendId = Convert.ToInt32(rd["ClienteVendedorId"]);
                    vtaVendId = Convert.ToInt32(rd["VentaVendedorId"]);
                    vtaEjecId = Convert.ToInt32(rd["VentaEjecutivoId"]);
                    vtaUserId = Convert.ToInt32(rd["VentaUsuarioId"]);
                    valorRecuperableOrd = Convert.ToDecimal(rd["ValorRecuperableOrden"]);
                    valorReclamoVenta = Convert.ToDecimal(rd["ValorReclamoVenta"]);
                    fDesdeOrd = rd["FechaDesde"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaDesde"]);
                    fHastaOrd = rd["FechaHasta"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(rd["FechaHasta"]);
                    anio = Convert.ToString(rd["Anio"]).Trim();
                    anioHasta = Convert.ToString(rd["AnioHasta"]).Trim();
                    vendido = Convert.ToBoolean(rd["Vendido"]);
                    tasaVenta = Convert.ToDecimal(rd["TasaVenta"]);
                    descuentoTexto = Convert.ToString(rd["DescuentoTexto"]).Trim();
                    cargoExtraVenta = Convert.ToDecimal(rd["CargoExtra"]);
                    ivaVenta = Convert.ToDecimal(rd["PorcentajeIva"]);
                    condVenta = Convert.ToString(rd["CondicionesPago"]).Trim();
                    totalVenta = Convert.ToDecimal(rd["TotalVenta"]);
                    anticipoVenta = Convert.ToDecimal(rd["AnticipoVenta"]);
                }
            }
        }

        private static VerificacionSriContratoDto CombinarDatosClienteSriYCrm(
            int ventaId,
            int clienteId,
            int servicioId,
            bool esEmpresa,
            string identificacionCrm,
            string razonSocialCrm,
            string repLegalCrm,
            string idRepCrm,
            string actContribCrm,
            string actEconCrm,
            string correoClienteCrm,
            bool forzarReconsultaSri,
            Func<string, DatosContribuyenteSriDto> proveedorSriOverride,
            out DatosContribuyenteSriDto sriDto,
            out string origenRazonSocial,
            out string origenActividad,
            out string origenRepresentante)
        {
            string idLimpio = NormalizarEspacios(identificacionCrm);
            string rsCrmLimpio = NormalizarEspacios(razonSocialCrm);
            string repCrmLimpio = NormalizarEspacios(repLegalCrm);
            string idRepCrmLimpio = NormalizarEspacios(idRepCrm);
            string actCrmLimpia = NormalizarEspacios(!string.IsNullOrWhiteSpace(actContribCrm) ? actContribCrm : actEconCrm);

            bool tieneRuc13 = ConsultaIdentificacionService.EsRucValido(idLimpio);
            sriDto = null;
            if (tieneRuc13)
            {
                sriDto = proveedorSriOverride != null
                    ? proveedorSriOverride(idLimpio)
                    : ConsultaIdentificacionService.ConsultarRucSriDetallado(idLimpio, forzarReconsultaSri);
                if (sriDto == null)
                {
                    sriDto = new DatosContribuyenteSriDto
                    {
                        ConsultaExitosa = false,
                        NumeroRuc = idLimpio,
                        MensajeError = "No fue posible recuperar los datos del contribuyente desde el servicio SRI. Verifique el RUC o intente nuevamente."
                    };
                }
            }

            bool sriOk = sriDto != null && sriDto.ConsultaExitosa;
            string rsSri = sriOk ? NormalizarEspacios(sriDto.RazonSocial) : string.Empty;
            string actSri = sriOk ? NormalizarEspacios(sriDto.ActividadEconomicaPrincipal) : string.Empty;
            string repSri = sriOk ? NormalizarEspacios(sriDto.RepresentanteLegalNombre) : string.Empty;
            string idRepSri = sriOk ? NormalizarEspacios(sriDto.RepresentanteLegalIdentificacion) : string.Empty;

            string razonFinal = !string.IsNullOrWhiteSpace(rsSri) ? rsSri : rsCrmLimpio;
            origenRazonSocial = !string.IsNullOrWhiteSpace(rsSri) ? "SRI" : (!string.IsNullOrWhiteSpace(rsCrmLimpio) ? "CRM" : string.Empty);

            string actividadFinal = !string.IsNullOrWhiteSpace(actSri) ? actSri : actCrmLimpia;
            origenActividad = !string.IsNullOrWhiteSpace(actSri) ? "SRI" : (!string.IsNullOrWhiteSpace(actCrmLimpia) ? "CRM" : string.Empty);

            bool repCrmValido = !string.IsNullOrWhiteSpace(repCrmLimpio)
                && !string.Equals(repCrmLimpio, razonFinal, StringComparison.OrdinalIgnoreCase)
                && !string.Equals(repCrmLimpio, rsCrmLimpio, StringComparison.OrdinalIgnoreCase);
            bool idRepCrmValido = !string.IsNullOrWhiteSpace(idRepCrmLimpio)
                && !string.Equals(idRepCrmLimpio, idLimpio, StringComparison.OrdinalIgnoreCase);

            bool repSriValido = !string.IsNullOrWhiteSpace(repSri)
                && !string.Equals(repSri, razonFinal, StringComparison.OrdinalIgnoreCase);
            bool idRepSriValido = !string.IsNullOrWhiteSpace(idRepSri)
                && !string.Equals(idRepSri, idLimpio, StringComparison.OrdinalIgnoreCase);

            string repFinal = repCrmValido ? repCrmLimpio : (repSriValido ? repSri : repCrmLimpio);
            string idRepFinal = idRepCrmValido ? idRepCrmLimpio : (idRepSriValido ? idRepSri : idRepCrmLimpio);

            if (!esEmpresa)
            {
                origenRepresentante = "NO_APLICA";
            }
            else if (repCrmValido && idRepCrmValido)
            {
                origenRepresentante = "CRM";
            }
            else if (!repCrmValido && !idRepCrmValido && repSriValido && idRepSriValido)
            {
                origenRepresentante = "SRI";
            }
            else if ((repCrmValido || idRepCrmValido) && (repSriValido || idRepSriValido))
            {
                origenRepresentante = "SRI + CRM";
            }
            else
            {
                origenRepresentante = !string.IsNullOrWhiteSpace(repFinal) || !string.IsNullOrWhiteSpace(idRepFinal) ? "CRM" : string.Empty;
            }

            bool usoRespaldoCrm = false;
            bool datosMinimosOk = false;
            string estadoTexto;
            string mensajeEstado;
            string mensajeValidacion = string.Empty;

            if (clienteId <= 0 || string.IsNullOrWhiteSpace(idLimpio))
            {
                estadoTexto = "RUC / Cédula faltante";
                mensajeEstado = "El cliente seleccionado no tiene registrada su cédula o RUC en el CRM.";
                mensajeValidacion = "El cliente no está correctamente identificado (nombre/razón social y cédula/RUC requeridos).";
            }
            else if (esEmpresa && !tieneRuc13)
            {
                estadoTexto = "RUC inválido";
                mensajeEstado = "El RUC registrado (" + idLimpio + ") no tiene 13 dígitos numéricos válidos para consultar al SRI.";
                mensajeValidacion = "No se puede generar el contrato de empresa (Servicio 68): el RUC registrado del cliente no tiene un formato válido de 13 dígitos.";
            }
            else if (tieneRuc13 && !sriOk)
            {
                bool crmCompleto = !string.IsNullOrWhiteSpace(rsCrmLimpio)
                    && (!esEmpresa || (!string.IsNullOrWhiteSpace(actCrmLimpia) && repCrmValido && idRepCrmValido));

                string detalleErrorSri = sriDto != null && !string.IsNullOrWhiteSpace(sriDto.MensajeError)
                    ? sriDto.MensajeError
                    : "No fue posible recuperar los datos del contribuyente desde el servicio SRI. Verifique el RUC o intente nuevamente.";

                if (crmCompleto)
                {
                    usoRespaldoCrm = true;
                    datosMinimosOk = true;
                    estadoTexto = "Respaldo CRM (sin confirmación SRI)";
                    mensajeEstado = detalleErrorSri + " Se utilizan los datos completos verificados en el CRM sin confirmación del SRI.";
                }
                else
                {
                    estadoTexto = "Error en consulta SRI";
                    mensajeEstado = detalleErrorSri;
                    mensajeValidacion = detalleErrorSri;
                }
            }
            else
            {
                if (string.IsNullOrWhiteSpace(razonFinal))
                {
                    estadoTexto = sriOk ? "Consultado SRI (incompleto)" : "Datos CRM incompletos";
                    mensajeEstado = "No se dispone del nombre o razón social del cliente.";
                    mensajeValidacion = "El cliente no está correctamente identificado (nombre/razón social y cédula/RUC requeridos).";
                }
                else if (esEmpresa)
                {
                    var faltantes = new List<string>();
                    if (string.IsNullOrWhiteSpace(repFinal))
                        faltantes.Add("nombre del Representante Legal");
                    if (string.IsNullOrWhiteSpace(idRepFinal))
                        faltantes.Add("cédula de ciudadanía del Representante Legal");
                    if (string.IsNullOrWhiteSpace(actividadFinal))
                        faltantes.Add("actividad económica principal de la empresa");

                    if (faltantes.Count > 0)
                    {
                        estadoTexto = sriOk ? "Consultado SRI (falta Rep. Legal)" : "Incompleto";
                        mensajeValidacion = "No se puede generar el contrato de empresa (Servicio 68): complete en la ficha del cliente el " + string.Join(", ", faltantes) + ".";
                        mensajeEstado = sriOk
                            ? "Datos del SRI recuperados correctamente (" + razonFinal + "), pero falta completar en la ficha del cliente: " + string.Join(", ", faltantes) + "."
                            : mensajeValidacion;
                    }
                    else if (string.Equals(idRepFinal.Trim(), idLimpio.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        estadoTexto = "Conflicto de identificación";
                        mensajeValidacion = "No se puede generar el contrato: la cédula del Representante Legal no puede ser igual al RUC de la compañía.";
                        mensajeEstado = mensajeValidacion;
                    }
                    else if (string.Equals(repFinal.Trim(), razonFinal.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        estadoTexto = "Conflicto en representante";
                        mensajeValidacion = "No se puede generar el contrato: el nombre del Representante Legal no debe duplicar la razón social de la compañía.";
                        mensajeEstado = mensajeValidacion;
                    }
                    else
                    {
                        datosMinimosOk = true;
                        estadoTexto = "Consultado SRI correctamente";
                        mensajeEstado = "Información empresarial verificada mediante SRI y combinada con los datos del representante legal (" + origenRepresentante + ").";
                    }
                }
                else
                {
                    datosMinimosOk = true;
                    estadoTexto = sriOk ? "Consultado SRI correctamente" : "Datos CRM (Cédula)";
                    mensajeEstado = sriOk
                        ? "Datos del contribuyente verificados en el servicio SRI."
                        : "Cliente identificado con cédula de 10 dígitos desde el CRM.";
                }
            }

            return new VerificacionSriContratoDto
            {
                VentaId = ventaId,
                ClienteId = clienteId,
                ServicioId = servicioId,
                EsEmpresa = esEmpresa,
                RucConsultado = idLimpio,
                RazonSocialSri = rsSri,
                ActividadEconomicaSri = actSri,
                EstadoContribuyenteSri = sriOk ? sriDto.EstadoContribuyenteRuc : string.Empty,
                TipoContribuyenteSri = sriOk ? sriDto.TipoContribuyente : string.Empty,
                RegimenSri = sriOk ? sriDto.Regimen : string.Empty,
                ObligadoContabilidadSri = sriOk ? sriDto.ObligadoLlevarContabilidad : string.Empty,
                RepresentanteLegalSri = repSri,
                CedulaRepresentanteSri = idRepSri,
                RazonSocialCombinada = razonFinal,
                ActividadEconomicaCombinada = actividadFinal,
                RepresentanteLegalCombinado = repFinal,
                CedulaRepresentanteCombinada = idRepFinal,
                RepresentanteLegalCrm = repCrmLimpio,
                CedulaRepresentanteCrm = idRepCrmLimpio,
                CorreoCliente = correoClienteCrm ?? string.Empty,
                ConsultaSriExitosa = sriOk,
                UsoRespaldoCrm = usoRespaldoCrm,
                DatosMinimosCompletos = datosMinimosOk,
                EstadoConsultaTexto = estadoTexto,
                MensajeEstadoSri = mensajeEstado,
                MensajeValidacionContrato = mensajeValidacion
            };
        }

        public static byte[] GenerarDocxDesdePlantilla(ContratoReclamoRentaDatosDto datos)
        {
            if (datos == null) throw new ArgumentNullException("datos");
            string plantillaPath = ResolverRutaPlantilla();
            byte[] templateBytes = File.ReadAllBytes(plantillaPath);

            using (var ms = new MemoryStream())
            {
                ms.Write(templateBytes, 0, templateBytes.Length);
                ms.Position = 0;

                using (var doc = WordprocessingDocument.Open(ms, true))
                {
                    var body = doc.MainDocumentPart.Document.Body;
                    var parrafos = body.Descendants<Paragraph>().ToList();
                    var es = CultureInfo.GetCultureInfo("es-EC");

                    foreach (var p in parrafos)
                    {
                        string texto = ObtenerTextoParrafo(p);
                        if (string.IsNullOrWhiteSpace(texto)) continue;

                        if (texto.StartsWith("PRIMERA:", StringComparison.OrdinalIgnoreCase) && texto.IndexOf("“EL ASESOR”", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            AplicarClausulaPrimera(p, datos);
                            continue;
                        }

                        if (texto.StartsWith("SEGUNDA:", StringComparison.OrdinalIgnoreCase) && texto.IndexOf("NATURALEZA", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            AplicarClausulaSegunda(p, datos.EjercicioFiscal);
                            continue;
                        }

                        if (texto.StartsWith("La tarifa aplicada será", StringComparison.OrdinalIgnoreCase))
                        {
                            string pctTarifa = FormatearNumeroSinCerosExtra(datos.PorcentajeTarifa);
                            string textoClausula4a = string.Format(es,
                                "La tarifa aplicada será el {0}%, más IVA sobre el valor aprobado mediante resolución, sin considerar los descuentos correspondientes por impuestos, deudas u obligaciones, ya sean vencidas o futuras, que correspondan a “EL CLIENTE”. La comisión será cancelada una vez que el SRI emita la resolución respectiva.",
                                pctTarifa);
                            ReemplazarParrafoCompletoLimpio(p, textoClausula4a);
                            continue;
                        }

                        if (texto.StartsWith("Un anticipo de", StringComparison.OrdinalIgnoreCase))
                        {
                            string textoClausula4b;
                            if (datos.TieneAnticipo)
                            {
                                string antTxt = datos.ValorAnticipo.ToString("N2", es);
                                string antLetras = ContratoServiciosRetencionIvaService.ConvertirDolaresALetras(datos.ValorAnticipo);
                                textoClausula4b = string.Format(es,
                                    "Un anticipo de ${0} ({1}), más IVA, este anticipo deberá ser pagado por “EL CLIENTE” a la firma del contrato. El saldo restante será abonado por \"EL CLIENTE\" de acuerdo con lo estipulado en la cláusula décima primera del presente contrato.",
                                    antTxt, antLetras);
                            }
                            else
                            {
                                string antCeroLetras = ContratoServiciosRetencionIvaService.ConvertirDolaresALetras(0m);
                                string totTxt = datos.HonorariosTotal.ToString("N2", es);
                                textoClausula4b = string.Format(es,
                                    "Un anticipo de $0,00 ({0}); la venta se registra sin anticipo inicial y el saldo total de honorarios (estimación referencial con IVA: USD {1}) será abonado por \"EL CLIENTE\" de acuerdo con lo estipulado en la cláusula décima primera del presente contrato.",
                                    antCeroLetras, totTxt);
                            }
                            ReemplazarParrafoCompletoLimpio(p, textoClausula4b);
                            continue;
                        }

                        if (texto.StartsWith("Copias o impresiones de las declaraciones de Impuesto a la Renta", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarParrafoCompletoLimpio(p,
                                string.Format("Copias o impresiones de las declaraciones de Impuesto a la Renta del ejercicio fiscal {0}.", datos.EjercicioFiscal));
                            continue;
                        }

                        if (texto.StartsWith("Estados financieros, estado de resultados y estado de situación financiera", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarParrafoCompletoLimpio(p,
                                string.Format("Estados financieros, estado de resultados y estado de situación financiera del año {0}.", datos.EjercicioFiscal));
                            continue;
                        }

                        if (texto.StartsWith("Libros Mayores de la cuenta retenciones en la fuente de Impuesto a la Renta", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarParrafoCompletoLimpio(p,
                                string.Format("Libros Mayores de la cuenta retenciones en la fuente de Impuesto a la Renta del año {0}, impresos y en archivos digitales transformados al formato del programa Excel, mismo que será entregado en CD. En este mayor debe estar identificado claramente el número de factura emitida por la compañía y el número de la retención realizada a la compañía al que pertenece cada uno de los asientos contables.", datos.EjercicioFiscal));
                            continue;
                        }

                        if (texto.StartsWith("Todos los comprobantes de retención en la fuente de Impuesto a la Renta", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarParrafoCompletoLimpio(p,
                                string.Format("Todos los comprobantes de retención en la fuente de Impuesto a la Renta, físicos y electrónicos correspondientes al ejercicio fiscal {0}.", datos.EjercicioFiscal));
                            continue;
                        }

                        if (texto.StartsWith("Libros Mayores de crédito tributario de rentas", StringComparison.OrdinalIgnoreCase))
                        {
                            ReemplazarParrafoCompletoLimpio(p,
                                string.Format("Libros Mayores de crédito tributario de rentas del ejercicio fiscal {0}.", datos.EjercicioFiscal));
                            continue;
                        }

                        if (texto.StartsWith("SÉPTIMA:", StringComparison.OrdinalIgnoreCase) && texto.IndexOf("EXIMIR", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            AplicarClausulaSeptima(p, datos.EjercicioFiscal);
                            continue;
                        }

                        if (texto.StartsWith("DÉCIMA CUARTA:", StringComparison.OrdinalIgnoreCase))
                        {
                            AplicarClausulaDecimaCuarta(p, datos.CorreoAsesor, datos.CorreoCliente);
                            continue;
                        }

                        if (texto.StartsWith("DÉCIMA QUINTA:", StringComparison.OrdinalIgnoreCase))
                        {
                            AplicarClausulaDecimaQuinta(p, datos.FechaGeneracionTexto);
                            continue;
                        }
                    }

                    ActualizarBloqueFirmaCliente(body, datos);
                    foreach (var h in body.Descendants<Highlight>().ToList())
                        h.Remove();
                    doc.MainDocumentPart.Document.Save();
                }

                return ms.ToArray();
            }
        }

        public static ContratoAlmacenadoDto GenerarYAlmacenarContratoEnCliente360(
            int ventaId, int usuarioId, ContratoParametrosGeneracionInput param = null)
        {
            if (usuarioId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida para generar el contrato.");

            var datos = ObtenerDatosContrato(ventaId, usuarioId, param);
            byte[] docxBytes = GenerarDocxDesdePlantilla(datos);
            string hashDocx = CalcularSha256(docxBytes);

            bool generadoComoPdf;
            byte[] archivoBytes = ContratoServiciosRetencionIvaService.ConvertirDocxAPdfSiPosible(docxBytes, out generadoComoPdf);
            string hashArchivo = CalcularSha256(archivoBytes);
            string ext = generadoComoPdf ? ".pdf" : ".docx";
            string mime = generadoComoPdf
                ? "application/pdf"
                : "application/vnd.openxmlformats-officedocument.wordprocessingml.document";

            string rutaFisica = null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        var previo = BuscarUltimoPorTipoEnConexion(cn, tx, ventaId, TipoAtencionContratoGenerado);
                        if (previo != null && previo.ArchivoConfirmadoEnDisco
                            && (string.Equals(previo.HashDocxSha256, hashDocx, StringComparison.OrdinalIgnoreCase)
                                || string.Equals(previo.HashSha256, hashArchivo, StringComparison.OrdinalIgnoreCase)))
                        {
                            tx.Commit();
                            try { previo.EnlaceDescarga = Cliente360DocumentosService.CrearEnlace(previo.ClienteId, usuarioId, "GESTION", previo.AtencionId); }
                            catch { previo.EnlaceDescarga = string.Empty; }
                            return previo;
                        }

                        datos.Version = previo == null ? 1 : previo.Version + 1;
                        string idLimpio = Regex.Replace(datos.NumeroIdentificacion ?? "CLIENTE", @"[^0-9A-Za-z_-]", "");
                        if (string.IsNullOrWhiteSpace(idLimpio)) idLimpio = "CLIENTE";
                        string nombreVisible = string.Format("Contrato_Reclamo_Renta_{0}_S{1}_v{2}{3}",
                            idLimpio, datos.ServicioId, datos.Version, ext);

                        string carpetaFisica = ResolverCarpetaCliente360();
                        Directory.CreateDirectory(carpetaFisica);
                        string nombreFisico = Guid.NewGuid().ToString("N") + ext;
                        rutaFisica = Path.Combine(carpetaFisica, nombreFisico);
                        string rutaVirtual = "~/Uploads/Xperticia360/" + nombreFisico;

                        File.WriteAllBytes(rutaFisica, archivoBytes);
                        if (!File.Exists(rutaFisica) || new FileInfo(rutaFisica).Length != archivoBytes.Length)
                            throw new IOException("No se pudo confirmar la escritura del contrato generado en Cliente 360.");

                        string comentario = ConstruirComentarioContratoGenerado(datos, hashArchivo, hashDocx);
                        int atencionId;
                        using (var cmd = new SqlCommand(@"
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@clienteId, @usuarioId, GETDATE(), @tipo, N'RESUELTO', @comentario, @archivoNombre, @archivoRuta, @archivoTipo, @tamano);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = datos.ClienteId;
                            cmd.Parameters.Add("@usuarioId", SqlDbType.Int).Value = usuarioId;
                            cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionContratoGenerado;
                            cmd.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmd.Parameters.Add("@archivoNombre", SqlDbType.NVarChar, 255).Value = nombreVisible;
                            cmd.Parameters.Add("@archivoRuta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmd.Parameters.Add("@archivoTipo", SqlDbType.NVarChar, 100).Value = mime;
                            cmd.Parameters.Add("@tamano", SqlDbType.Int).Value = archivoBytes.Length;
                            atencionId = Convert.ToInt32(cmd.ExecuteScalar());
                        }

                        if (atencionId <= 0)
                            throw new InvalidOperationException("Cliente 360 no confirmó el registro del contrato generado.");

                        RegistrarHistorialOrden(cn, tx, datos.OrdenId, usuarioId, rutaVirtual,
                            string.Format(CultureInfo.GetCultureInfo("es-EC"),
                                "Contrato de servicios Reclamo de Renta v{0} generado (Tarifa: {1:0.##}%, Condición: {2}, Ejercicio fiscal: {3}) y almacenado en Cliente 360 (Atención #{4}).",
                                datos.Version, datos.PorcentajeTarifa,
                                datos.TieneAnticipo ? ("CON ANTICIPO " + datos.PorcentajeAnticipo.ToString("0.##", CultureInfo.InvariantCulture) + "%") : "CONTADO",
                                datos.EjercicioFiscal, atencionId));

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        if (!string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica))
                        {
                            try { File.Delete(rutaFisica); } catch { }
                        }
                        throw;
                    }
                }
            }

            var guardado = ObtenerUltimoContratoGenerado(ventaId, usuarioId);
            if (guardado == null || guardado.AtencionId <= 0 || !guardado.ArchivoConfirmadoEnDisco)
                throw new InvalidOperationException("No se pudo confirmar el contrato generado en Cliente 360.");
            return guardado;
        }

        public static ContratoAlmacenadoDto AlmacenarContratoFirmadoEnCliente360(
            int ventaId, string nombreArchivoOriginal, string contentType, byte[] contenido, int usuarioId)
        {
            if (ventaId <= 0)
                throw new InvalidOperationException("Identificador de venta no válido.");
            if (usuarioId <= 0)
                throw new InvalidOperationException("Sesión de usuario no válida para cargar el contrato firmado.");

            ValidarArchivoFirmado(nombreArchivoOriginal, contenido);

            string nombreLimpio = Path.GetFileName(nombreArchivoOriginal).Trim();
            string ext = (Path.GetExtension(nombreLimpio) ?? ".pdf").Trim().ToLowerInvariant();
            string tipoMime = ResolverMimeFirmado(ext, contentType);
            string sha256 = CalcularSha256(contenido);

            string rutaFisicaNueva = null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    try
                    {
                        int clienteId, ordenId, servicioId;
                        string razonSocial, identificacion, servicioNombre;
                        using (var cmdInfo = new SqlCommand(@"
                            SELECT TOP 1
                                V.idCliente,
                                ISNULL(O.Id, 0) AS OrdenId,
                                V.idServicio,
                                ISNULL(C.nombreRazonSocial, N'') AS RazonSocial,
                                ISNULL(C.numeroIdentificacion, N'') AS Identificacion,
                                ISNULL(S.descripcion, N'') AS ServicioNombre,
                                ISNULL(O.Estado, N'') AS EstadoOrden
                            FROM dbo.GTCLIENTESSERVICIOS V WITH (HOLDLOCK)
                            INNER JOIN dbo.CLIENTES C ON C.codCliente = V.idCliente
                            INNER JOIN dbo.GTSERVICIOS S ON S.idServicio = V.idServicio
                            LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                            WHERE V.sec = @ventaId
                              AND ISNULL(V.estadoEliminado, 'NO') <> 'SI'
                              AND ISNULL(V.estado, '') NOT IN ('ELIMINADO', 'COTIZACION');", cn, tx))
                        {
                            cmdInfo.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                            using (var rd = cmdInfo.ExecuteReader())
                            {
                                if (!rd.Read())
                                    throw new InvalidOperationException("No se encontró la venta #" + ventaId + " para asociar el contrato firmado.");
                                servicioId = Convert.ToInt32(rd["idServicio"]);
                                if (!EsServicioAplicable(servicioId))
                                    throw new InvalidOperationException("La carga de contrato firmado de Reclamo de Renta aplica únicamente a los servicios 68 y 69.");
                                if (string.Equals(Convert.ToString(rd["EstadoOrden"]).Trim(), "CANCELAR", StringComparison.OrdinalIgnoreCase))
                                    throw new InvalidOperationException("No se puede cargar un contrato firmado sobre una orden cancelada.");

                                clienteId = Convert.ToInt32(rd["idCliente"]);
                                ordenId = Convert.ToInt32(rd["OrdenId"]);
                                razonSocial = Convert.ToString(rd["RazonSocial"]).Trim();
                                identificacion = Convert.ToString(rd["Identificacion"]).Trim();
                                servicioNombre = Convert.ToString(rd["ServicioNombre"]).Trim();
                            }
                        }

                        var hashesSinFirma = ObtenerHashesPorTipoEnConexion(cn, tx, ventaId, TipoAtencionContratoGenerado);
                        if (hashesSinFirma.Contains(sha256))
                            throw new InvalidOperationException("No se puede aceptar como contrato firmado el documento generado sin firma. Firme el contrato y cargue el archivo firmado.");

                        var previo = BuscarUltimoPorTipoEnConexion(cn, tx, ventaId, TipoAtencionContratoFirmado);
                        if (previo != null && previo.ArchivoConfirmadoEnDisco
                            && string.Equals(previo.HashSha256, sha256, StringComparison.OrdinalIgnoreCase))
                        {
                            tx.Commit();
                            try { previo.EnlaceDescarga = Cliente360DocumentosService.CrearEnlace(previo.ClienteId, usuarioId, "GESTION", previo.AtencionId); }
                            catch { previo.EnlaceDescarga = string.Empty; }
                            return previo;
                        }

                        int nuevaVersion = previo == null ? 1 : previo.Version + 1;
                        string carpetaFisica = ResolverCarpetaCliente360();
                        Directory.CreateDirectory(carpetaFisica);
                        string nombreSeguro = Guid.NewGuid().ToString("N") + ext;
                        rutaFisicaNueva = Path.Combine(carpetaFisica, nombreSeguro);
                        string rutaVirtual = "~/Uploads/Xperticia360/" + nombreSeguro;

                        File.WriteAllBytes(rutaFisicaNueva, contenido);
                        if (!File.Exists(rutaFisicaNueva) || new FileInfo(rutaFisicaNueva).Length != contenido.Length)
                            throw new IOException("No se pudo confirmar la escritura física del contrato firmado en Cliente 360.");

                        string comentario = string.Format(CultureInfo.InvariantCulture,
                            "Contrato firmado por el cliente. Venta #{0}. Orden #{1}. Servicio #{2} ({3}). Cliente: {4} ({5}). Versión: v{6}. SHA256: {7}",
                            ventaId, ordenId, servicioId, servicioNombre, razonSocial, identificacion, nuevaVersion, sha256);
                        if (comentario.Length > 2000) comentario = comentario.Substring(0, 2000);

                        int atencionId;
                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Comentario,
                                 ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes, Estado)
                            VALUES
                                (@clienteId, @usuarioId, GETDATE(), @tipo, @comentario,
                                 @archivoNombre, @archivoRuta, @archivoTipo, @tamano, N'RESUELTO');
                            SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                        {
                            cmdIns.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                            cmdIns.Parameters.Add("@usuarioId", SqlDbType.Int).Value = usuarioId;
                            cmdIns.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = TipoAtencionContratoFirmado;
                            cmdIns.Parameters.Add("@comentario", SqlDbType.NVarChar, 2000).Value = comentario;
                            cmdIns.Parameters.Add("@archivoNombre", SqlDbType.NVarChar, 255).Value = nombreLimpio;
                            cmdIns.Parameters.Add("@archivoRuta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmdIns.Parameters.Add("@archivoTipo", SqlDbType.NVarChar, 100).Value = tipoMime;
                            cmdIns.Parameters.Add("@tamano", SqlDbType.Int).Value = contenido.Length;
                            atencionId = Convert.ToInt32(cmdIns.ExecuteScalar());
                        }

                        if (atencionId <= 0)
                            throw new InvalidOperationException("No se pudo registrar el contrato firmado en Cliente 360.");

                        using (var cmdUpdVenta = new SqlCommand(@"
                            IF COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ContratoFirmado') IS NOT NULL
                               AND COL_LENGTH('dbo.GTCLIENTESSERVICIOS', 'ContratoArchivoRuta') IS NOT NULL
                            BEGIN
                                UPDATE dbo.GTCLIENTESSERVICIOS
                                   SET ContratoFirmado = 1,
                                       FechaContratoFirmado = ISNULL(FechaContratoFirmado, GETDATE()),
                                       ContratoArchivoNombre = @nombre,
                                       ContratoArchivoRuta = @ruta,
                                       FechaContratoCarga = GETDATE(),
                                       UsuarioContratoCarga = @usuario
                                 WHERE sec = @ventaId;
                            END", cn, tx))
                        {
                            cmdUpdVenta.Parameters.Add("@nombre", SqlDbType.NVarChar, 255).Value = nombreLimpio;
                            cmdUpdVenta.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                            cmdUpdVenta.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                            cmdUpdVenta.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                            cmdUpdVenta.ExecuteNonQuery();
                        }

                        RegistrarHistorialOrden(cn, tx, ordenId, usuarioId, rutaVirtual,
                            "Contrato firmado del cliente almacenado en Cliente 360 (Atención #" + atencionId + ", v" + nuevaVersion + ", Archivo: " + nombreLimpio + ").");

                        tx.Commit();
                    }
                    catch
                    {
                        try { tx.Rollback(); } catch { }
                        if (!string.IsNullOrEmpty(rutaFisicaNueva) && File.Exists(rutaFisicaNueva))
                        {
                            try { File.Delete(rutaFisicaNueva); } catch { }
                        }
                        throw;
                    }
                }
            }

            var confirmado = ObtenerUltimoContratoFirmado(ventaId, usuarioId);
            if (confirmado == null || confirmado.AtencionId <= 0 || !confirmado.ArchivoConfirmadoEnDisco)
                throw new InvalidOperationException("No se pudo confirmar el respaldo del contrato firmado en Cliente 360.");
            return confirmado;
        }

        public static byte[] LeerArchivoAlmacenado(int atencionId, int ventaId, int usuarioId, string tipoAtencion, out string nombreArchivo, out string mimeType)
        {
            return ContratoServiciosRetencionIvaService.LeerArchivoAlmacenado(atencionId, ventaId, usuarioId, tipoAtencion, out nombreArchivo, out mimeType);
        }

        private static void ValidarAccesoUsuario(SqlConnection cn, int usuarioId)
        {
            int perfil;
            using (var cmd = new SqlCommand("SELECT ISNULL(tipoUsuario, 0) FROM dbo.Usuario WHERE usu_secuencial = @u AND usu_estado = 'A'", cn))
            {
                cmd.Parameters.Add("@u", SqlDbType.Int).Value = usuarioId;
                object val = cmd.ExecuteScalar();
                if (val == null || val == DBNull.Value)
                    throw new InvalidOperationException("El usuario autenticado no está activo.");
                perfil = Convert.ToInt32(val);
            }
            bool autorizado = perfil == 1 || perfil == 7 || perfil == 13 || perfil == 17
                || OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COMERCIAL")
                || OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS")
                || OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "SERVICIO_CLIENTE")
                || OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "COBRANZA");
            if (!autorizado)
                throw new InvalidOperationException("No tiene permisos para generar o consultar contratos de esta venta.");
        }

        private static void ResolverAsesorYCorreo(SqlConnection cn, int candidatoId, int usuarioSesionId, out int usuarioId, out string nombreAsesor, out string correoAsesor)
        {
            usuarioId = 0;
            nombreAsesor = string.Empty;
            correoAsesor = string.Empty;

            int[] intentos = candidatoId > 0 && usuarioSesionId > 0 && candidatoId != usuarioSesionId
                ? new[] { candidatoId, usuarioSesionId }
                : new[] { candidatoId > 0 ? candidatoId : usuarioSesionId };

            foreach (int idBuscar in intentos)
            {
                if (idBuscar <= 0) continue;
                using (var cmd = new SqlCommand(@"
                    SELECT TOP 1
                        U.usu_secuencial,
                        ISNULL(U.usu_nombre, N'') AS NombreUsuario,
                        ISNULL(U.email, N'') AS Email1,
                        ISNULL(U.usu_email, N'') AS Email2,
                        ISNULL(V.email, N'') AS EmailVendedor,
                        ISNULL(V.nombre, N'') AS NombreVendedor
                    FROM dbo.Usuario U
                    LEFT JOIN dbo.VENDEDOR V ON V.idUsuario = U.usu_secuencial
                    WHERE U.usu_secuencial = @id
                       OR U.idVendedor = @id
                       OR V.sec = @id;", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = idBuscar;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            int uid = Convert.ToInt32(rd["usu_secuencial"]);
                            string nom = Convert.ToString(rd["NombreUsuario"]).Trim();
                            if (string.IsNullOrWhiteSpace(nom))
                                nom = Convert.ToString(rd["NombreVendedor"]).Trim();

                            string mail = ResolverCorreoAsesorPorRegla(nom,
                                Convert.ToString(rd["Email1"]),
                                Convert.ToString(rd["Email2"]),
                                Convert.ToString(rd["EmailVendedor"]));

                            if (usuarioId <= 0)
                            {
                                usuarioId = uid;
                                nombreAsesor = nom;
                            }
                            if (!string.IsNullOrWhiteSpace(mail))
                            {
                                usuarioId = uid;
                                nombreAsesor = nom;
                                correoAsesor = mail;
                                break;
                            }
                        }
                    }
                }
            }

            if (usuarioId <= 0 || string.IsNullOrWhiteSpace(nombreAsesor))
                throw new InvalidOperationException("No se pudo identificar al vendedor o asesor asociado a la venta en el CRM.");
            if (string.IsNullOrWhiteSpace(correoAsesor))
            {
                using (var cmdInst = new SqlCommand(@"
                    SELECT TOP 1 COALESCE(NULLIF(LTRIM(RTRIM(email)), N''), NULLIF(LTRIM(RTRIM(usu_email)), N''))
                    FROM dbo.Usuario
                    WHERE usu_estado = 'A'
                      AND (NULLIF(LTRIM(RTRIM(email)), N'') IS NOT NULL OR NULLIF(LTRIM(RTRIM(usu_email)), N'') IS NOT NULL)
                    ORDER BY CASE WHEN usu_nombre LIKE '%OFICINA%' THEN 0 ELSE 1 END, usu_secuencial;", cn))
                {
                    object mailInst = cmdInst.ExecuteScalar();
                    if (mailInst != null && mailInst != DBNull.Value)
                        correoAsesor = ResolverCorreoValido(Convert.ToString(mailInst));
                }
                if (string.IsNullOrWhiteSpace(correoAsesor))
                    correoAsesor = "servicioalcliente@numerosasesores.com";
            }
        }

        private static string ResolverCorreoAsesorPorRegla(string nombreAsesor, params string[] correosCrm)
        {
            string norm = ContratoServicios.Normalizar(nombreAsesor);
            if (norm.Contains("ERICK") && norm.Contains("CEDENO"))
                return "ecedeno@numerosasesores.com";
            if (norm.Contains("SILVANA") && norm.Contains("MORALES"))
                return "smorales@numerosasesores.com";

            return ResolverCorreoValido(correosCrm);
        }

        private static string ResolverCorreoCliente(SqlConnection cn, int clienteId, int servicioId, string correoPrincipal, string correoOficina)
        {
            string correo = ResolverCorreoValido(correoPrincipal, correoOficina);
            if (correo.Length > 0 || servicioId != OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                return correo;

            using (var cmd = new SqlCommand(@"
                SELECT descripcion
                FROM dbo.GTEMAILPARAM
                WHERE idCliente=@cliente AND estado=1 AND area='natural'
                ORDER BY sec DESC;", cn))
            {
                cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = clienteId;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        correo = ResolverCorreoValido(Convert.ToString(rd[0]));
                        if (correo.Length > 0)
                            return correo;
                    }
                }
            }
            return string.Empty;
        }

        private static string ResolverCorreoValido(params string[] candidatos)
        {
            if (candidatos == null) return string.Empty;
            foreach (string raw in candidatos)
            {
                string limpio = (raw ?? string.Empty).Trim();
                if (string.IsNullOrWhiteSpace(limpio)) continue;
                foreach (string parte in limpio.Split(new[] { ';', ',', ' ' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    string c = parte.Trim();
                    if (ContratoServiciosRetencionIvaService.EsEmailValido(c)) return c;
                }
            }
            return string.Empty;
        }

        private static decimal ObtenerMontoAnticipoPersistido(SqlConnection cn, int ventaId, int clienteId, decimal anticipoColumnaVenta)
        {
            decimal monto = 0m;
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID('dbo.CobranzaPagoValidacion', 'U') IS NOT NULL AND OBJECT_ID('dbo.CobranzaDocumento', 'U') IS NOT NULL
                BEGIN
                    SELECT TOP 1 ISNULL(SUM(PV.MontoPagado), 0)
                    FROM dbo.CobranzaPagoValidacion PV
                    INNER JOIN dbo.CobranzaDocumento D ON D.IdDocumentoCartera = PV.IdDocumentoCartera
                    WHERE D.OrigenDocumento = 'GTCLIENTESSERVICIOS'
                      AND D.IdOrigen = @ventaId
                      AND D.IdCliente = @clienteId
                      AND ISNULL(PV.EsGlobal, 0) = 0
                      AND PV.Estado IN ('STAND_BY', 'VERIFICADO', 'ASIGNADO');
                END
                ELSE
                    SELECT CAST(0 AS DECIMAL(18,2));", cn))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cmd.Parameters.Add("@clienteId", SqlDbType.Int).Value = clienteId;
                object res = cmd.ExecuteScalar();
                if (res != null && res != DBNull.Value)
                    monto = Convert.ToDecimal(res);
            }
            return monto > 0m ? monto : anticipoColumnaVenta;
        }

        private static string FormatearNumeroSinCerosExtra(decimal val)
        {
            return decimal.Round(val, 2, MidpointRounding.AwayFromZero).ToString("0.##", CultureInfo.GetCultureInfo("es-EC"));
        }

        private static string NormalizarEspacios(string s)
        {
            return Regex.Replace((s ?? string.Empty).Trim(), @"\s+", " ");
        }

        private static void AplicarClausulaPrimera(Paragraph p, ContratoReclamoRentaDatosDto datos)
        {
            var rPrProsa = ObtenerRPrProsaLimpio(p);
            ConservarPrefijoHastaMarca(p, "“EL ASESOR”");
            string sufijo;
            if (datos.EsEmpresa)
            {
                sufijo = string.Format(
                    "; y, por otra parte, {0}, portador(a) de la cédula de ciudadanía Nro. {1}, en calidad de Gerente General y como tal Representante Legal de la compañía {2}, con RUC Nro. {3}, quien realiza actividades de {4}, a quien en adelante se denominará “EL CLIENTE”.",
                    datos.RepresentanteLegal, datos.CedulaRepresentante, datos.RazonSocial, datos.NumeroIdentificacion, datos.ActividadEconomica);
            }
            else
            {
                string idDoc = (datos.NumeroIdentificacion != null && datos.NumeroIdentificacion.Trim().Length == 13)
                    ? ("con RUC Nro. " + datos.NumeroIdentificacion)
                    : ("portador(a) de la cédula de ciudadanía Nro. " + datos.NumeroIdentificacion);
                string actPart = string.IsNullOrWhiteSpace(datos.ActividadEconomica)
                    ? string.Empty
                    : (", quien realiza actividades de " + datos.ActividadEconomica);
                sufijo = string.Format(
                    "; y, por otra parte, {0}, {1}{2}, por sus propios y personales derechos, a quien en adelante se denominará “EL CLIENTE”.",
                    datos.RazonSocial, idDoc, actPart);
            }
            p.AppendChild(CrearRunConRPr(sufijo, rPrProsa));
        }

        private static void AplicarClausulaSegunda(Paragraph p, string ejercicioFiscal)
        {
            var rPrProsa = ObtenerRPrProsaLimpio(p);
            ConservarPrefijoHastaMarca(p, "por concepto de Impuesto a la Renta por el ejercicio");
            string sufijo = string.Format(
                " fiscal {0}.  Por su parte, “EL ASESOR” expresa que cuenta con experiencia, capacidad e infraestructura humana y técnica necesaria para garantizar la prestación de los servicios que el “EL CLIENTE” contrata.",
                ejercicioFiscal);
            p.AppendChild(CrearRunConRPr(sufijo, rPrProsa));
        }

        private static void AplicarClausulaSeptima(Paragraph p, string ejercicioFiscal)
        {
            var rPrProsa = ObtenerRPrProsaLimpio(p);
            ConservarPrefijoHastaMarca(p, "por concepto de la recuperación,");
            string sufijo = string.Format(" por el periodo fiscal {0}.", ejercicioFiscal);
            p.AppendChild(CrearRunConRPr(sufijo, rPrProsa));
        }

        private static void AplicarClausulaDecimaCuarta(Paragraph p, string correoAsesor, string correoCliente)
        {
            var rPrProsa = ObtenerRPrProsaLimpio(p);
            ConservarPrefijoHastaMarca(p, "NOTIFICACIONES");
            string sufijo = string.Format(
                ". - Las notificaciones que le correspondan a “EL ASESOR” enviar al correo electrónico: {0} y de “EL CLIENTE” al correo electrónico: {1}.",
                correoAsesor, correoCliente);
            p.AppendChild(CrearRunConRPr(sufijo, rPrProsa));
        }

        private static void AplicarClausulaDecimaQuinta(Paragraph p, string fechaGeneracionTexto)
        {
            var rPrProsa = ObtenerRPrProsaLimpio(p);
            ConservarPrefijoHastaMarca(p, "Capital de la República,");
            string sufijo = string.Format(" el {0}.", fechaGeneracionTexto);
            p.AppendChild(CrearRunConRPr(sufijo, rPrProsa));
        }

        private static void ActualizarBloqueFirmaCliente(Body body, ContratoReclamoRentaDatosDto datos)
        {
            foreach (var tbl in body.Descendants<Table>())
            {
                foreach (var tc in tbl.Descendants<TableCell>())
                {
                    var parrafosCelda = tc.Elements<Paragraph>().ToList();
                    int idxElCliente = parrafosCelda.FindIndex(p => ObtenerTextoParrafo(p).Trim().Equals("EL CLIENTE", StringComparison.OrdinalIgnoreCase));
                    if (idxElCliente < 0) continue;

                    int restantes = parrafosCelda.Count - (idxElCliente + 1);
                    if (restantes >= 3)
                    {
                        string l1 = datos.EsEmpresa ? datos.RepresentanteLegal : datos.RazonSocial;
                        string l2 = datos.EsEmpresa ? "Representante Legal" : ("C.I. / RUC: " + datos.NumeroIdentificacion);
                        string l3 = datos.EsEmpresa ? datos.RazonSocial : string.Empty;
                        ReemplazarParrafoCompletoLimpio(parrafosCelda[idxElCliente + 1], l1);
                        ReemplazarParrafoCompletoLimpio(parrafosCelda[idxElCliente + 2], l2);
                        ReemplazarParrafoCompletoLimpio(parrafosCelda[idxElCliente + 3], l3);
                    }
                    else if (restantes == 2)
                    {
                        var pNombreCargo = parrafosCelda[idxElCliente + 1];
                        var pEmpresa = parrafosCelda[idxElCliente + 2];
                        var rPr1 = ObtenerRPrProsaLimpio(pNombreCargo);
                        foreach (var r in pNombreCargo.Elements<Run>().ToList()) r.Remove();

                        if (datos.EsEmpresa)
                        {
                            var runRep = CrearRunConRPr(datos.RepresentanteLegal, rPr1);
                            runRep.AppendChild(new Break());
                            runRep.AppendChild(new Text("Representante Legal") { Space = SpaceProcessingModeValues.Preserve });
                            pNombreCargo.AppendChild(runRep);
                            ReemplazarParrafoConRPrActual(pEmpresa, datos.RazonSocial);
                        }
                        else
                        {
                            pNombreCargo.AppendChild(CrearRunConRPr(datos.RazonSocial, rPr1));
                            ReemplazarParrafoCompletoLimpio(pEmpresa, "C.I. / RUC: " + datos.NumeroIdentificacion);
                        }
                    }
                    return;
                }
            }
        }

        private static string ObtenerTextoParrafo(Paragraph p)
        {
            return string.Concat(p.Elements<Run>().SelectMany(r => r.Elements<Text>()).Select(t => t.Text));
        }

        private static RunProperties ObtenerRPrProsaLimpio(Paragraph p)
        {
            if (p.ParagraphProperties != null && p.ParagraphProperties.ParagraphMarkRunProperties != null)
            {
                foreach (var h in p.ParagraphProperties.ParagraphMarkRunProperties.Elements<Highlight>().ToList())
                    h.Remove();
            }
            Run run = p.Elements<Run>()
                .FirstOrDefault(r => r.RunProperties == null || r.RunProperties.Bold == null)
                ?? p.Elements<Run>().LastOrDefault();
            RunProperties rPr = (run != null && run.RunProperties != null)
                ? (RunProperties)run.RunProperties.CloneNode(true)
                : new RunProperties();
            LimpiarHighlight(rPr);
            return rPr;
        }

        private static void ReemplazarParrafoConRPrActual(Paragraph p, string nuevoTexto)
        {
            if (p.ParagraphProperties != null && p.ParagraphProperties.ParagraphMarkRunProperties != null)
            {
                foreach (var h in p.ParagraphProperties.ParagraphMarkRunProperties.Elements<Highlight>().ToList())
                    h.Remove();
            }
            Run runBase = p.Elements<Run>().FirstOrDefault();
            RunProperties rPr = (runBase != null && runBase.RunProperties != null)
                ? (RunProperties)runBase.RunProperties.CloneNode(true)
                : ObtenerRPrProsaLimpio(p);
            LimpiarHighlight(rPr);
            foreach (var r in p.Elements<Run>().ToList())
                r.Remove();
            p.AppendChild(CrearRunConRPr(nuevoTexto, rPr));
        }

        private static void LimpiarHighlight(RunProperties rPr)
        {
            if (rPr == null) return;
            foreach (var h in rPr.Elements<Highlight>().ToList())
                h.Remove();
        }

        private static Run CrearRunConRPr(string texto, RunProperties rPrPlantilla)
        {
            var run = new Run();
            if (rPrPlantilla != null)
            {
                var rPr = (RunProperties)rPrPlantilla.CloneNode(true);
                LimpiarHighlight(rPr);
                run.AppendChild(rPr);
            }
            run.AppendChild(new Text(texto ?? string.Empty) { Space = SpaceProcessingModeValues.Preserve });
            return run;
        }

        private static void ReemplazarParrafoCompletoLimpio(Paragraph p, string nuevoTexto)
        {
            var rPr = ObtenerRPrProsaLimpio(p);
            foreach (var r in p.Elements<Run>().ToList())
                r.Remove();
            p.AppendChild(CrearRunConRPr(nuevoTexto, rPr));
        }

        private static void ConservarPrefijoHastaMarca(Paragraph p, string marca)
        {
            var runs = p.Elements<Run>().ToList();
            var sb = new StringBuilder();
            int cutoff = -1;
            int offsetEnRun = 0;

            for (int i = 0; i < runs.Count; i++)
            {
                string rt = string.Concat(runs[i].Elements<Text>().Select(t => t.Text));
                int prevLen = sb.Length;
                sb.Append(rt);
                string acumulado = sb.ToString();
                int idx = acumulado.IndexOf(marca, StringComparison.OrdinalIgnoreCase);
                if (idx >= 0)
                {
                    int finMarca = idx + marca.Length;
                    cutoff = i;
                    offsetEnRun = Math.Max(0, finMarca - prevLen);
                    break;
                }
            }

            if (cutoff < 0) return;

            string rtCutoff = string.Concat(runs[cutoff].Elements<Text>().Select(t => t.Text));
            if (offsetEnRun < rtCutoff.Length)
            {
                string conservar = rtCutoff.Substring(0, offsetEnRun);
                var rPrCut = runs[cutoff].RunProperties == null ? null : (RunProperties)runs[cutoff].RunProperties.CloneNode(true);
                LimpiarHighlight(rPrCut);
                foreach (var t in runs[cutoff].Elements<Text>().ToList()) t.Remove();
                runs[cutoff].RemoveAllChildren<LastRenderedPageBreak>();
                if (rPrCut != null)
                {
                    runs[cutoff].RemoveAllChildren<RunProperties>();
                    runs[cutoff].PrependChild(rPrCut);
                }
                runs[cutoff].AppendChild(new Text(conservar) { Space = SpaceProcessingModeValues.Preserve });
            }

            for (int j = cutoff + 1; j < runs.Count; j++)
            {
                runs[j].Remove();
            }
        }

        private static ContratoAlmacenadoDto ObtenerUltimoPorTipo(int ventaId, string tipoAtencion, int usuarioEnlace)
        {
            if (ventaId <= 0) return null;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                var doc = BuscarUltimoPorTipoEnConexion(cn, null, ventaId, tipoAtencion);
                if (doc != null && usuarioEnlace > 0 && doc.ArchivoConfirmadoEnDisco)
                {
                    try { doc.EnlaceDescarga = Cliente360DocumentosService.CrearEnlace(doc.ClienteId, usuarioEnlace, "GESTION", doc.AtencionId); }
                    catch { doc.EnlaceDescarga = string.Empty; }
                }
                return doc;
            }
        }

        private static ContratoAlmacenadoDto BuscarUltimoPorTipoEnConexion(SqlConnection cn, SqlTransaction tx, int ventaId, string tipoAtencion)
        {
            const string sql = @"
                SELECT TOP 1
                    A.Id AS AtencionId,
                    A.ClienteId,
                    A.UsuarioId,
                    COALESCE(NULLIF(LTRIM(RTRIM(U.usu_nombre)), N''), N'Usuario #' + CONVERT(NVARCHAR(20), A.UsuarioId)) AS UsuarioNombre,
                    A.FechaAtencion,
                    A.ArchivoNombre,
                    A.ArchivoRuta,
                    ISNULL(A.ArchivoTamanoBytes, 0) AS TamanoBytes,
                    ISNULL(A.Comentario, N'') AS Comentario,
                    V.idServicio AS ServicioId,
                    ISNULL(O.Id, 0) AS OrdenId
                FROM dbo.Xperticia360Atencion A WITH (HOLDLOCK)
                INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = @ventaId AND V.idCliente = A.ClienteId
                LEFT JOIN dbo.GTORDENESDEVOLUCIONES O ON O.VentaId = V.sec
                LEFT JOIN dbo.Usuario U ON U.usu_secuencial = A.UsuarioId
                WHERE A.TipoAtencion = @tipo
                  AND A.Estado = N'RESUELTO'
                  AND NULLIF(LTRIM(RTRIM(A.ArchivoRuta)), N'') IS NOT NULL
                  AND CHARINDEX(N'Venta #' + CONVERT(NVARCHAR(20), @ventaId) + N'.', A.Comentario) > 0
                ORDER BY A.Id DESC;";

            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = tipoAtencion;
                using (var rd = cmd.ExecuteReader())
                {
                    if (!rd.Read()) return null;
                    string rutaVirtual = Convert.ToString(rd["ArchivoRuta"]).Trim();
                    string rutaFisica = ResolverRutaFisica(rutaVirtual);
                    string comentario = Convert.ToString(rd["Comentario"]);

                    return new ContratoAlmacenadoDto
                    {
                        AtencionId = Convert.ToInt32(rd["AtencionId"]),
                        ClienteId = Convert.ToInt32(rd["ClienteId"]),
                        VentaId = ventaId,
                        OrdenId = Convert.ToInt32(rd["OrdenId"]),
                        ServicioId = Convert.ToInt32(rd["ServicioId"]),
                        TipoDocumental = tipoAtencion,
                        ArchivoNombre = Convert.ToString(rd["ArchivoNombre"]).Trim(),
                        ArchivoRuta = rutaVirtual,
                        FechaRegistro = Convert.ToDateTime(rd["FechaAtencion"]),
                        UsuarioId = Convert.ToInt32(rd["UsuarioId"]),
                        UsuarioNombre = Convert.ToString(rd["UsuarioNombre"]).Trim(),
                        Version = ExtraerEntero(comentario, @"Versión:\s*v(\d+)", 1),
                        HashSha256 = ExtraerHash(comentario, @"\bSHA256:\s*([0-9a-fA-F]{64})"),
                        HashDocxSha256 = ExtraerHash(comentario, @"\bDOCXSHA256:\s*([0-9a-fA-F]{64})"),
                        TamanoBytes = Convert.ToInt32(rd["TamanoBytes"]),
                        CondicionPago = ExtraerValorSimple(comentario, @"Condición:\s*([A-Z0-9_]+)"),
                        PorcentajeAnticipo = ExtraerDecimal(comentario, @"AnticipoPct:\s*([0-9]+(?:[.,][0-9]+)?)"),
                        ArchivoConfirmadoEnDisco = !string.IsNullOrEmpty(rutaFisica) && File.Exists(rutaFisica)
                    };
                }
            }
        }

        private static HashSet<string> ObtenerHashesPorTipoEnConexion(SqlConnection cn, SqlTransaction tx, int ventaId, string tipoAtencion)
        {
            var hashes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            const string sql = @"
                SELECT ISNULL(A.Comentario, N'') AS Comentario
                FROM dbo.Xperticia360Atencion A WITH (HOLDLOCK)
                INNER JOIN dbo.GTCLIENTESSERVICIOS V ON V.sec = @ventaId AND V.idCliente = A.ClienteId
                WHERE A.TipoAtencion = @tipo
                  AND CHARINDEX(N'Venta #' + CONVERT(NVARCHAR(20), @ventaId) + N'.', A.Comentario) > 0;";

            using (var cmd = new SqlCommand(sql, cn, tx))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 100).Value = tipoAtencion;
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        string c = Convert.ToString(rd["Comentario"]);
                        string h1 = ExtraerHash(c, @"\bSHA256:\s*([0-9a-fA-F]{64})");
                        string h2 = ExtraerHash(c, @"\bDOCXSHA256:\s*([0-9a-fA-F]{64})");
                        if (!string.IsNullOrEmpty(h1)) hashes.Add(h1);
                        if (!string.IsNullOrEmpty(h2)) hashes.Add(h2);
                    }
                }
            }
            return hashes;
        }

        private static string ConstruirComentarioContratoGenerado(ContratoReclamoRentaDatosDto d, string shaArchivo, string shaDocx)
        {
            string antPct = d.TieneAnticipo ? d.PorcentajeAnticipo.ToString("0.##", CultureInfo.InvariantCulture) : "0";
            string texto = string.Format(CultureInfo.InvariantCulture,
                "Contrato de servicios Reclamo de Renta generado. Venta #{0}. Orden #{1}. Servicio #{2} ({3}). Tarifa: {4}%. Condición: {5}. AnticipoPct: {6}. ValorAnticipo: {7:0.00}. Total: {8:0.00}. EjercicioFiscal: {9}. Versión: v{10}. DOCXSHA256: {11}. SHA256: {12}",
                d.VentaId, d.OrdenId, d.ServicioId, d.ServicioNombre,
                d.PorcentajeTarifa.ToString("0.##", CultureInfo.InvariantCulture),
                d.TieneAnticipo ? "CON_ANTICIPO" : "CONTADO",
                antPct, d.ValorAnticipo, d.HonorariosTotal,
                d.EjercicioFiscal, d.Version, shaDocx, shaArchivo);
            return texto.Length > 2000 ? texto.Substring(0, 2000) : texto;
        }

        private static void RegistrarHistorialOrden(SqlConnection cn, SqlTransaction tx, int ordenId, int usuarioId, string rutaVirtual, string observacion)
        {
            if (ordenId <= 0) return;
            using (var cmdHist = new SqlCommand(@"
                IF OBJECT_ID('dbo.GTOrdenDevolucionHistorial','U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.GTOrdenDevolucionHistorial
                        (OrdenId, Etapa, Departamento, Aceptacion, Observaciones, Evidencia, UsuarioId, Fecha)
                    SELECT TOP 1 G.OrdenId, G.Etapa, G.Departamento, G.Aceptacion, @obs, @evidencia, @usuario, GETDATE()
                    FROM dbo.GTOrdenDevolucionGestion G
                    WHERE G.OrdenId = @ordenId;
                END", cn, tx))
            {
                cmdHist.Parameters.Add("@ordenId", SqlDbType.Int).Value = ordenId;
                cmdHist.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = observacion.Length > 1000 ? observacion.Substring(0, 1000) : observacion;
                cmdHist.Parameters.Add("@evidencia", SqlDbType.NVarChar, 500).Value = rutaVirtual;
                cmdHist.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId;
                cmdHist.ExecuteNonQuery();
            }
        }

        private static void ValidarArchivoFirmado(string nombreArchivo, byte[] contenido)
        {
            if (string.IsNullOrWhiteSpace(nombreArchivo) || contenido == null || contenido.Length == 0)
                throw new InvalidOperationException("Debe adjuntar el contrato firmado por el cliente para continuar.");

            string ext = (Path.GetExtension(nombreArchivo) ?? string.Empty).Trim().ToLowerInvariant();
            if (!ExtensionesFirmadoPermitidas.Contains(ext))
                throw new InvalidOperationException("El formato del contrato firmado no está permitido. Formatos permitidos: PDF, JPG, JPEG, PNG, WEBP.");

            if (contenido.Length > TamanoMaximoBytes)
                throw new InvalidOperationException("El archivo del contrato firmado supera el tamaño máximo permitido (10 MB).");

            if (!FirmaBinariaValida(ext, contenido))
                throw new InvalidOperationException("El contenido del archivo no corresponde al formato declarado (" + ext.TrimStart('.').ToUpperInvariant() + ").");
        }

        private static bool FirmaBinariaValida(string ext, byte[] bytes)
        {
            if (bytes.Length < 4) return false;
            if (ext == ".pdf") return bytes[0] == 0x25 && bytes[1] == 0x50 && bytes[2] == 0x44 && bytes[3] == 0x46;
            if (ext == ".png") return bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
            if (ext == ".jpg" || ext == ".jpeg") return bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            if (ext == ".webp")
                return bytes.Length >= 12 && bytes[0] == 0x52 && bytes[1] == 0x49 && bytes[2] == 0x46 && bytes[3] == 0x46
                    && bytes[8] == 0x57 && bytes[9] == 0x45 && bytes[10] == 0x42 && bytes[11] == 0x50;
            return false;
        }

        private static string ResolverMimeFirmado(string ext, string contentType)
        {
            if (!string.IsNullOrWhiteSpace(contentType) && contentType.Length <= 100)
                return contentType.Trim();
            switch (ext)
            {
                case ".pdf": return "application/pdf";
                case ".png": return "image/png";
                case ".webp": return "image/webp";
                default: return "image/jpeg";
            }
        }

        private static string ResolverCarpetaCliente360()
        {
            string virtualPath = HostingEnvironment.MapPath(CarpetaCliente360Virtual);
            if (!string.IsNullOrWhiteSpace(virtualPath)) return virtualPath;
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360");
        }

        private static string ResolverRutaFisica(string rutaVirtual)
        {
            if (string.IsNullOrWhiteSpace(rutaVirtual)) return null;
            string limpia = rutaVirtual.Trim();
            string fisica = HostingEnvironment.MapPath(limpia);
            if (!string.IsNullOrWhiteSpace(fisica)) return fisica;
            string nombre = Path.GetFileName(limpia.Replace('/', Path.DirectorySeparatorChar));
            return string.IsNullOrWhiteSpace(nombre)
                ? null
                : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Uploads", "Xperticia360", nombre);
        }

        private static int ExtraerEntero(string texto, string patron, int defecto)
        {
            var m = Regex.Match(texto ?? string.Empty, patron, RegexOptions.IgnoreCase);
            int val;
            return m.Success && int.TryParse(m.Groups[1].Value, out val) && val > 0 ? val : defecto;
        }

        private static decimal? ExtraerDecimal(string texto, string patron)
        {
            var m = Regex.Match(texto ?? string.Empty, patron, RegexOptions.IgnoreCase);
            decimal val;
            if (m.Success && decimal.TryParse(m.Groups[1].Value.Replace(",", "."), NumberStyles.Number, CultureInfo.InvariantCulture, out val))
                return val;
            return null;
        }

        private static string ExtraerHash(string texto, string patron)
        {
            var m = Regex.Match(texto ?? string.Empty, patron, RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.ToLowerInvariant() : string.Empty;
        }

        private static string ExtraerValorSimple(string texto, string patron)
        {
            var m = Regex.Match(texto ?? string.Empty, patron, RegexOptions.IgnoreCase);
            return m.Success ? m.Groups[1].Value.Trim() : string.Empty;
        }

        private static string CalcularSha256(byte[] contenido)
        {
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(contenido);
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++)
                    sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }
    }
}
