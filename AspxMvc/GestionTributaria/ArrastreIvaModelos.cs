using System;
using System.Collections.Generic;

namespace AspxMvc.GestionTributaria
{
    public static class TipoMovimientoArrastre
    {
        public const string IngresoOriginal = "INGRESO_ORIGINAL";
        public const string CompensacionDebito = "COMPENSACION_DEBITO";
        public const string ReservaOrden = "RESERVA_ORDEN";
        public const string SolicitudSri = "SOLICITUD_SRI";
        public const string DevolucionEfectiva = "DEVOLUCION_EFECTIVA";
        public const string GlosaRechazo = "GLOSA_RECHAZO";
        public const string DesistimientoReserva = "DESISTIMIENTO_RESERVA";
        public const string LiberacionAnulacion = "LIBERACION_ANULACION";
    }

    public static class EstadoAuditoriaComprobante
    {
        public const string Registrado = "REGISTRADO";
        public const string Validado = "VALIDADO";
        public const string Pendiente = "PENDIENTE_REVISION";
        public const string Compensado = "COMPENSADO";
        public const string ReservadoCrm = "RESERVADO_CRM";
        public const string SolicitadoSri = "SOLICITUD_SRI";
        public const string DevueltoTotal = "DEVUELTO_TOTAL";
        public const string DevueltoParcial = "DEVUELTO_PARCIAL";
        public const string GlosadoDefinitivo = "GLOSADO_DEFINITIVO";
        public const string Anulado = "ANULADO";
    }

    [Serializable]
    public class ArrastrePeriodoDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int Anio { get; set; }
        public int Mes { get; set; }
        public int NumeroPeriodoSecuencia { get; set; }
        public string NombrePeriodo { get; set; }

        public int NumeroVersion { get; set; }
        public bool EsVersionVigente { get; set; }
        public string TipoDeclaracion { get; set; }
        public string NumeroFormularioSRI { get; set; }
        public string NumeroFormularioSustituye { get; set; }
        public DateTime? FechaPresentacionSRI { get; set; }

        // Formulario 104 Declarado
        public decimal Dec411 { get; set; }
        public decimal Dec419 { get; set; }
        public decimal Dec482 { get; set; }
        public decimal Dec499 { get; set; }
        public decimal Dec510 { get; set; }
        public decimal Dec519 { get; set; }
        public decimal Dec563 { get; set; }
        public decimal Dec564 { get; set; }
        public decimal Dec601 { get; set; }
        public decimal Dec602 { get; set; }
        public decimal Dec605 { get; set; }
        public decimal Dec606 { get; set; }
        public decimal Dec609 { get; set; }
        public decimal Dec613 { get; set; }
        public decimal Dec615 { get; set; }
        public decimal Dec617 { get; set; }
        public decimal Dec620 { get; set; }

        // Mayores Contables Auditados
        public decimal? MayorDebitoVentas { get; set; }
        public decimal? MayorCreditoCompras { get; set; }
        public decimal? MayorRetenciones { get; set; }
        public decimal FisicoRetenciones { get; set; }

        // Recalculado Auditado (Criterio Prudencial de Asesoría)
        public decimal BaseDebitoAjustado { get; set; }
        public decimal BaseCreditoAjustado { get; set; }
        public decimal ImpuestoCausadoAjustado { get; set; }
        public decimal CreditoMesAjustado { get; set; }
        public decimal SaldoProxAdquisicionesAjustado { get; set; }
        public decimal SaldoProxRetencionesAjustado { get; set; }
        public decimal SubtotalPagarAjustado { get; set; }

        // Retenciones que quedan no compensadas en este período
        public decimal RetencionesNoCompensadasMes { get; set; }

        public decimal AjusteLevantamiento { get; set; }
        public string ObservacionesAuditoria { get; set; }
        public int UsuarioModifica { get; set; }
        public DateTime FechaModificacion { get; set; }

        // Metadatos de la Declaración oficial (PDF / XML)
        public string RucContribuyente { get; set; }
        public string RazonSocialContribuyente { get; set; }
        public string CodigoVerificadorSRI { get; set; }
        public string EstadoDeclaracion { get; set; }
        public string ArchivoOrigen { get; set; }
        public int PaginasProcesadas { get; set; }
        public string DetalleCasillasJson { get; set; }

        public ArrastrePeriodoDto()
        {
            NumeroVersion = 1;
            EsVersionVigente = true;
            TipoDeclaracion = "ORIGINAL";
            Dec563 = 1.0000m;
            FechaModificacion = DateTime.Now;
        }
    }

    [Serializable]
    public class ArrastreComprobanteDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int? ExpedienteDocumentoId { get; set; }

        public string RucEmisor { get; set; }
        public string RazonSocialEmisor { get; set; }
        public string TipoComprobanteRetenido { get; set; }
        public string EstablecimientoFactura { get; set; }
        public string PuntoEmisionFactura { get; set; }
        public string SecuencialFactura { get; set; }
        public DateTime FechaEmisionFactura { get; set; }

        public bool EsElectronico { get; set; }
        public string ClaveAccesoSRI { get; set; }
        public string NumeroAutorizacionFisica { get; set; }
        public string EstablecimientoRetencion { get; set; }
        public string PuntoEmisionRetencion { get; set; }
        public string SecuencialRetencion { get; set; }
        public DateTime FechaEmisionRetencion { get; set; }
        public DateTime FechaPagoEfectiva { get; set; }

        public decimal BaseImponible { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal ValorRetenidoTotal { get; set; }

        public decimal ValorCompensado { get; set; }
        public decimal ValorReservado { get; set; }
        public decimal ValorSolicitado { get; set; }
        public decimal ValorDevuelto { get; set; }
        public decimal ValorRechazado { get; set; }

        public decimal ValorDisponible
        {
            get
            {
                decimal disp = ValorRetenidoTotal - ValorCompensado - ValorReservado - ValorSolicitado - ValorDevuelto - ValorRechazado;
                return disp > 0 ? disp : 0;
            }
        }

        public int PeriodoFiscalAnio { get; set; }
        public int PeriodoFiscalMes { get; set; }
        public string EstadoAuditoria { get; set; }
        public bool AlertaCaducidad5Anios { get; set; }
        public bool EsMadurado6Meses { get; set; }

        public string HashSha256Documento { get; set; }
        public int UsuarioCarga { get; set; }
        public DateTime FechaCarga { get; set; }

        public string NumeroComprobanteRetencionFormateado
        {
            get
            {
                return string.Format("{0}-{1}-{2}", EstablecimientoRetencion, PuntoEmisionRetencion, SecuencialRetencion);
            }
        }

        public string NumeroFacturaFormateado
        {
            get
            {
                return string.Format("{0}-{1}-{2}", EstablecimientoFactura, PuntoEmisionFactura, SecuencialFactura);
            }
        }

        public string EjercicioFiscal
        {
            get { return PeriodoFiscalAnio.ToString(); }
            set
            {
                int anio;
                if (int.TryParse(value, out anio)) PeriodoFiscalAnio = anio;
            }
        }

        public string NumeroAutorizacionSRI
        {
            get { return !string.IsNullOrEmpty(ClaveAccesoSRI) ? ClaveAccesoSRI : NumeroAutorizacionFisica; }
            set
            {
                if (EsElectronico)
                    ClaveAccesoSRI = value;
                else
                    NumeroAutorizacionFisica = value;
            }
        }

        public string TipoEmision
        {
            get { return EsElectronico ? "E" : "F"; }
            set { EsElectronico = (value == "E" || value == "ELECTRONICA"); }
        }

        // Trazabilidad y Conciliación Multi-fuente
        public bool ExisteEnXml { get; set; }
        public bool ExisteEnLevantamientoSri { get; set; }
        public bool ExisteEnMayor { get; set; }
        public string OrigenDato { get; set; } // "XML", "SRI_EXCEL", "FISICO_MANUAL", "MAYOR"
        public decimal DiferenciaValorSriVsXml { get; set; }
        public string ObservacionConciliacion { get; set; }
        public string ObservacionesAuditoria { get; set; }

        public ArrastreComprobanteDto()
        {
            EsElectronico = true;
            EstadoAuditoria = EstadoAuditoriaComprobante.Registrado;
            FechaCarga = DateTime.Now;
            ExisteEnXml = true;
            OrigenDato = "XML";
        }
    }

    [Serializable]
    public class ArrastreMovimientoDto
    {
        public int Id { get; set; }
        public int ComprobanteId { get; set; }
        public int OrdenId { get; set; }
        public DateTime FechaMovimiento { get; set; }
        public int UsuarioId { get; set; }

        public string TipoMovimiento { get; set; }
        public decimal MontoMovimiento { get; set; }
        public decimal SaldoDisponibleResultante { get; set; }
        public string EstadoAnterior { get; set; }
        public string EstadoNuevo { get; set; }

        public string TipoDocumentoSustento { get; set; }
        public string NumeroDocumentoSustento { get; set; }
        public int? ExpedienteDocumentoId { get; set; }
        public string Observaciones { get; set; }

        public ArrastreMovimientoDto()
        {
            FechaMovimiento = DateTime.Now;
        }
    }

    [Serializable]
    public class ArrastreResumenDto
    {
        public decimal TotalDebitoFiscalAuditado { get; set; }
        public decimal TotalCreditoComprasAuditado { get; set; }
        public decimal SaldoInicialRetenciones { get; set; }
        public decimal TotalRetencionesRecibidasAuditadas { get; set; }
        public decimal TotalRetencionesCompensadas { get; set; }
        public decimal SaldoTributarioDeclaradoFinCadena { get; set; }
        public decimal SaldoTributarioAuditadoFinCadena { get; set; }

        public decimal CreditoTotalDisponibleDocumental { get; set; }
        public decimal CreditoElegibleArt69 { get; set; }
        public decimal CreditoEnProcesoMaduracion { get; set; }
        public decimal CreditoReservadoOrden { get; set; }
        public decimal CreditoSolicitadoFormal { get; set; }
        public decimal CreditoDevueltoEfectivo { get; set; }
        public decimal CreditoGlosadoDefinitivo { get; set; }
        public decimal CreditoPendienteFuturo { get; set; }

        public bool CumplePresuncionSeisMeses { get; set; }
        public int CantidadPeriodosConSaldoAFavor { get; set; }
        public int TotalComprobantes { get; set; }
        public int ComprobantesValidos { get; set; }
        public int ComprobantesAlertaCaducidad { get; set; }
    }

    public static class TipoMayorContable
    {
        public const string RetencionesIva = "RETENCIONES_IVA";
        public const string IvaVentas = "IVA_VENTAS";
        public const string IvaCompras = "IVA_COMPRAS";
        public const string CreditoAdquisiciones = "CREDITO_ADQUISICIONES";
        public const string CreditoRetenciones = "CREDITO_RETENCIONES";
    }

    public static class EstadoConciliacionEnum
    {
        public const string Conciliado = "CONCILIADO";
        public const string ConDiferencias = "CON_DIFERENCIAS";
        public const string Pendiente = "PENDIENTE";
    }

    [Serializable]
    public class ArrastreCuentaMayorDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string TipoMayor { get; set; }
        public string CodigoCuenta { get; set; }
        public string NombreCuenta { get; set; }
        public decimal SaldoInicial { get; set; }
        public decimal Debitos { get; set; }
        public decimal Creditos { get; set; }
        public decimal SaldoFinal { get; set; }
        public string ArchivoOrigen { get; set; }
        public DateTime FechaCarga { get; set; }
        public int UsuarioCarga { get; set; }

        public ArrastreCuentaMayorDto()
        {
            FechaCarga = DateTime.Now;
        }
    }

    [Serializable]
    public class ArrastreConciliacionRubroDto
    {
        public string Rubro { get; set; } // Retenciones IVA, IVA Ventas, IVA Compras, Crédito Adquisiciones, Crédito Retenciones
        public string TipoMayor { get; set; }
        public string CodigoCuentaContable { get; set; }
        public string NombreCuentaContable { get; set; }
        public decimal ValorDeclarado { get; set; }
        public decimal ValorLevantadoSri { get; set; }
        public decimal ValorMayor { get; set; }
        public decimal SaldoInicialMayor { get; set; }
        public decimal DebitosMayor { get; set; }
        public decimal CreditosMayor { get; set; }
        public decimal SaldoFinalMayor { get; set; }
        public decimal DiferenciaDeclaradoVsMayor { get; set; }
        public decimal DiferenciaDeclaradoVsLevantado { get; set; }
        public decimal DiferenciaLevantadoVsMayor { get; set; }
        public string EstadoConciliacion { get; set; }
        public string ObservacionesJustificacion { get; set; }
        public string ArchivoOrigen { get; set; }
        public bool EsJustificado { get; set; }
        public bool MayorCargado { get; set; }
        public string OrigenFuente { get; set; }
    }

    [Serializable]
    public class ArrastreConciliacionPeriodoDto
    {
        public int PeriodoMes { get; set; }
        public int PeriodoAnio { get; set; }
        public string NombrePeriodo { get; set; }
        public List<ArrastreConciliacionRubroDto> Rubros { get; set; }
        public string EstadoGlobalPeriodo { get; set; }
        public bool TieneDiferenciasSinResolver { get; set; }
        public string ObservacionesAsesor { get; set; }
        public bool ValidadoPorAsesor { get; set; }
        public DateTime? FechaValidacion { get; set; }
        public int? UsuarioValidaId { get; set; }

        public ArrastreConciliacionPeriodoDto()
        {
            Rubros = new List<ArrastreConciliacionRubroDto>();
            EstadoGlobalPeriodo = EstadoConciliacionEnum.Pendiente;
        }
    }

    [Serializable]
    public class CalculoCadenaResultado
    {
        public List<ArrastrePeriodoDto> Periodos { get; set; }
        public List<ArrastreComprobanteDto> Comprobantes { get; set; }
        public List<ArrastreMovimientoDto> Movimientos { get; set; }
        public List<ArrastreConciliacionPeriodoDto> Conciliaciones { get; set; }
        public ArrastreResumenDto Resumen { get; set; }

        public CalculoCadenaResultado()
        {
            Periodos = new List<ArrastrePeriodoDto>();
            Comprobantes = new List<ArrastreComprobanteDto>();
            Movimientos = new List<ArrastreMovimientoDto>();
            Conciliaciones = new List<ArrastreConciliacionPeriodoDto>();
            Resumen = new ArrastreResumenDto();
        }
    }

    [Serializable]
    public class ArrastreDiferenciasDto
    {
        public string NombrePeriodo { get; set; }
        public decimal Dec499 { get; set; }
        public decimal Rec499 { get; set; }
        public decimal Dif499 { get { return Rec499 - Dec499; } }

        public decimal Dec564 { get; set; }
        public decimal Rec564 { get; set; }
        public decimal Dif564 { get { return Rec564 - Dec564; } }

        public decimal Dec601 { get; set; }
        public decimal Rec601 { get; set; }
        public decimal Dif601 { get { return Rec601 - Dec601; } }

        public decimal Dec609 { get; set; }
        public decimal Rec609 { get; set; }
        public decimal Dif609 { get { return Rec609 - Dec609; } }

        public decimal Dec615 { get; set; }
        public decimal Rec615 { get; set; }
        public decimal Dif615 { get { return Rec615 - Dec615; } }

        public decimal Dec617 { get; set; }
        public decimal Rec617 { get; set; }
        public decimal Dif617 { get { return Rec617 - Dec617; } }

        public decimal Dec620 { get; set; }
        public decimal Rec620 { get; set; }
        public decimal Dif620 { get { return Rec620 - Dec620; } }
    }

    [Serializable]
    public class ArrastreAnalisisAutDto
    {
        public string NombrePeriodo { get; set; }
        public decimal VentaDeclarada { get; set; }
        public decimal? VentaMayor { get; set; }
        public decimal VentaAuditada { get; set; }
        public string VentaCriterio { get; set; }

        public decimal CompraDeclarada { get; set; }
        public decimal? CompraMayor { get; set; }
        public decimal CompraAuditada { get; set; }
        public string CompraCriterio { get; set; }

        public decimal RetDeclarada { get; set; }
        public decimal? RetMayor { get; set; }
        public decimal RetFisico { get; set; }
        public decimal RetAuditada { get; set; }
        public string RetCriterio { get; set; }

        public string EstadoPeriodo { get; set; }
    }

    [Serializable]
    public class ArrastreCalculoRealDto
    {
        public string NombrePeriodo { get; set; }
        public decimal RetDeclaradas { get; set; }
        public decimal RetValidadas { get; set; }
        public decimal SaldoDeclarado617 { get; set; }
        public decimal SaldoAuditado617 { get; set; }
        public decimal SaldoReal617 { get; set; }
        public decimal DesviacionContable { get { return SaldoReal617 - SaldoAuditado617; } }
        public string Aplicabilidad { get; set; }
    }

    [Serializable]
    public class ArrastreDecRecalculadaFilaDto
    {
        public string Casilla { get; set; }
        public string Descripcion { get; set; }
        public decimal ValorOriginal { get; set; }
        public decimal ValorRecalculado { get; set; }
        public decimal Diferencia { get { return ValorRecalculado - ValorOriginal; } }
        public string FormulaAplicada { get; set; }
        public string FuenteOrigen { get; set; }
    }
}
