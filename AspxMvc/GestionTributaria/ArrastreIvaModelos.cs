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

    public static class EstadoConciliacionComprobante
    {
        public const string Conciliado = "CONCILIADO";
        public const string NoIncluidoListado = "NO_INCLUIDO_LISTADO";
        public const string SinRespaldo = "SIN_RESPALDO";
        public const string DiferenciaValor = "DIFERENCIA_VALOR";
        public const string PosibleDuplicado = "POSIBLE_DUPLICADO";
        public const string PeriodoPorVerificar = "PERIODO_POR_VERIFICAR";
        public const string PendienteRevision = "PENDIENTE_REVISION";
    }

    public static class EstadoAprobacionComprobante
    {
        public const string Pendiente = "PENDIENTE";
        public const string Aprobado = "APROBADO";
        public const string Rechazado = "RECHAZADO";
    }

    [Serializable]
    public class ArrastrePeriodoDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int Anio { get; set; }
        public int Mes { get; set; }
        public int NumeroPeriodoSecuencia { get; set; }
        private string _nombrePeriodo;
        public string NombrePeriodo
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_nombrePeriodo))
                {
                    if (EsPeriodicidadSemestral && Anio > 1900 && (Semestre == 1 || Semestre == 2))
                    {
                        return Semestre == 1
                            ? string.Format("Primer semestre {0}", Anio)
                            : string.Format("Segundo semestre {0}", Anio);
                    }
                    if (Mes >= 1 && Mes <= 12 && Anio > 1900)
                    {
                        try
                        {
                            var dt = new DateTime(Anio, Mes, 1);
                            return dt.ToString("MMMM yyyy", new System.Globalization.CultureInfo("es-EC"));
                        }
                        catch { }
                    }
                }
                return _nombrePeriodo ?? string.Empty;
            }
            set { _nombrePeriodo = value; }
        }

        public int NumeroVersion { get; set; }
        public bool EsVersionVigente { get; set; }
        public string TipoDeclaracion { get; set; }
        public string NumeroFormularioSRI { get; set; }
        public string NumeroFormularioSustituye { get; set; }
        public DateTime? FechaPresentacionSRI { get; set; }
        public bool EsPendienteConfirmacion { get; set; }

        // Indicadores de Control de Conflictos y Validación Normativa
        private bool _esPeriodicidadSemestral;
        public bool EsPeriodicidadSemestral
        {
            get { return _esPeriodicidadSemestral || string.Equals(_periodicidad, "SEMESTRAL", StringComparison.OrdinalIgnoreCase); }
            set
            {
                _esPeriodicidadSemestral = value;
                _periodicidad = value ? "SEMESTRAL" : "MENSUAL";
            }
        }
        private string _periodicidad = "MENSUAL";
        public string Periodicidad
        {
            get { return EsPeriodicidadSemestral ? "SEMESTRAL" : "MENSUAL"; }
            set
            {
                _periodicidad = string.Equals(value, "SEMESTRAL", StringComparison.OrdinalIgnoreCase) ? "SEMESTRAL" : "MENSUAL";
                _esPeriodicidadSemestral = string.Equals(_periodicidad, "SEMESTRAL", StringComparison.OrdinalIgnoreCase);
            }
        }
        /// <summary>0 = mensual, 1 = primer semestre (ene-jun), 2 = segundo semestre (jul-dic).</summary>
        public byte Semestre { get; set; }
        public byte? MesInicio { get; set; }
        public byte? MesFin { get; set; }
        public int MesInicioCobertura
        {
            get
            {
                if (MesInicio.HasValue && MesInicio.Value >= 1 && MesInicio.Value <= 12) return MesInicio.Value;
                if (EsPeriodicidadSemestral) return Semestre == 2 ? 7 : 1;
                return Mes;
            }
        }
        public int MesFinCobertura
        {
            get
            {
                if (MesFin.HasValue && MesFin.Value >= 1 && MesFin.Value <= 12) return MesFin.Value;
                if (EsPeriodicidadSemestral) return Semestre == 2 ? 12 : 6;
                return Mes;
            }
        }
        public bool TienePeriodoIdentificable
        {
            get
            {
                if (Anio < 1990 || Anio > 2100) return false;
                if (EsPeriodicidadSemestral) return Semestre == 1 || Semestre == 2;
                return Mes >= 1 && Mes <= 12;
            }
        }
        public bool CubreMes(int anio, int mes)
        {
            if (!TienePeriodoIdentificable || Anio != anio || mes < 1 || mes > 12) return false;
            return mes >= MesInicioCobertura && mes <= MesFinCobertura;
        }
        public bool EsMismoPeriodoDeclaracion(ArrastrePeriodoDto otro)
        {
            if (otro == null) return false;
            if (Anio != otro.Anio) return false;
            if (EsPeriodicidadSemestral != otro.EsPeriodicidadSemestral) return false;
            return EsPeriodicidadSemestral ? (Semestre == otro.Semestre) : (Mes == otro.Mes);
        }
        public bool SeSuperponeCon(ArrastrePeriodoDto otro)
        {
            if (otro == null || !TienePeriodoIdentificable || !otro.TienePeriodoIdentificable) return false;
            if (Anio != otro.Anio) return false;
            return MesInicioCobertura <= otro.MesFinCobertura && otro.MesInicioCobertura <= MesFinCobertura;
        }
        public string DetallePeriodicidad { get; set; }
        public bool EsDuplicadoConflicto { get; set; }
        public string DetalleConflicto { get; set; }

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
        public decimal? MayorSaldoFinal { get; set; }
        public decimal FisicoRetenciones { get; set; }
        public bool TieneLevantamientoFisico { get; set; }
        public decimal RetencionAuditada { get; set; }

        // Recalculado Auditado (Criterio Prudencial de Asesoría)
        public decimal BaseDebitoAjustado { get; set; }
        public decimal BaseCreditoAjustado { get; set; }
        public decimal ImpuestoCausadoAjustado { get; set; }
        public decimal CreditoMesAjustado { get; set; }
        public decimal SaldoAnteriorAdquisicionesAjustado { get; set; }
        public decimal SaldoAnteriorRetencionesAjustado { get; set; }
        public decimal SaldoProxAdquisicionesAjustado { get; set; }
        public decimal SaldoProxRetencionesAjustado { get; set; }
        public decimal SaldoProxRetencionesReal { get; set; }
        public decimal SubtotalPagarAjustado { get; set; }

        // Retenciones que quedan no compensadas en este período
        public decimal RetencionesNoCompensadasMes { get; set; }

        public decimal AjusteLevantamiento { get; set; }
        public decimal? SaldoInicialManual { get; set; }
        public string ObservacionesAuditoria { get; set; }
        public List<ArrastreDetalleRetencionIvaDto> DetallesRetencionIva { get; set; }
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

        [NonSerialized]
        private Dictionary<string, decimal> _mapaCasillas;

        public decimal ObtenerCasilla(string codigo)
        {
            if (string.IsNullOrEmpty(codigo)) return 0m;
            codigo = codigo.Trim();

            // 1. Valores mapeados a propiedades directas de DTO
            switch (codigo)
            {
                case "411": return Dec411;
                case "419": return Dec419;
                case "482": return Dec482;
                case "499": return Dec499;
                case "510": return Dec510;
                case "519": return Dec519;
                case "563": return Dec563 > 0 ? Dec563 : 1.0000m;
                case "564": return Dec564;
                case "601": return Dec601;
                case "602": return Dec602;
                case "605": return Dec605;
                case "606": return Dec606;
                case "609": return Dec609;
                case "613": return Dec613;
                case "615": return Dec615;
                case "617": return Dec617;
                case "620": return Dec620;
            }

            // 2. Extraer del mapa de casillas completo (JSON o manuales)
            if (_mapaCasillas == null)
            {
                CargarMapaCasillas();
            }

            decimal val;
            if (_mapaCasillas.TryGetValue(codigo, out val))
                return val;

            // 3. Fallbacks coherentes con el Formulario 104
            switch (codigo)
            {
                case "421": return Dec482 > 0 ? Dec482 : (Dec411 > 0 ? Math.Round(Dec411 * 0.15m, 2) : 0m);
                case "429": return Dec482 > 0 ? Dec482 : (Dec419 > 0 ? Math.Round(Dec419 * 0.15m, 2) : 0m);
                case "480": return Dec411 > 0 ? Dec411 : 0m;
                case "484": return Dec482 > 0 ? Dec482 : Dec499;
                case "520": return Dec564 > 0 ? Dec564 : (Dec510 > 0 ? Math.Round(Dec510 * 0.15m, 2) : 0m);
                case "529": return Dec564 > 0 ? Dec564 : (Dec519 > 0 ? Math.Round(Dec519 * 0.15m, 2) : 0m);
                default: return 0m;
            }
        }

        public void EstablecerCasilla(string codigo, decimal valor, bool esManual = false)
        {
            if (string.IsNullOrEmpty(codigo)) return;
            codigo = codigo.Trim();

            if (_mapaCasillas == null)
                CargarMapaCasillas();

            _mapaCasillas[codigo] = valor;

            switch (codigo)
            {
                case "411": Dec411 = valor; break;
                case "419": Dec419 = valor; break;
                case "482": Dec482 = valor; break;
                case "499": Dec499 = valor; break;
                case "510": Dec510 = valor; break;
                case "519": Dec519 = valor; break;
                case "563": Dec563 = valor; break;
                case "564": Dec564 = valor; break;
                case "601": Dec601 = valor; break;
                case "602": Dec602 = valor; break;
                case "605": Dec605 = valor; break;
                case "606": Dec606 = valor; break;
                case "609": Dec609 = valor; break;
                case "613": Dec613 = valor; break;
                case "615": Dec615 = valor; break;
                case "617": Dec617 = valor; break;
                case "620": Dec620 = valor; break;
            }

            if (esManual)
            {
                RegistrarModificacionManual(codigo, valor);
            }
        }

        public bool EsCasillaModificada(string codigo)
        {
            if (string.IsNullOrEmpty(ObservacionesAuditoria) || !ObservacionesAuditoria.StartsWith("MANUAL:"))
                return false;
            try
            {
                string json = ObservacionesAuditoria.Substring(7);
                var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(json);
                return dict != null && dict.ContainsKey(codigo);
            }
            catch { return false; }
        }

        public void RegistrarModificacionManual(string codigo, decimal valor)
        {
            try
            {
                Dictionary<string, decimal> dict = null;
                if (!string.IsNullOrEmpty(ObservacionesAuditoria) && ObservacionesAuditoria.StartsWith("MANUAL:"))
                {
                    string json = ObservacionesAuditoria.Substring(7);
                    dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(json);
                }
                if (dict == null) dict = new Dictionary<string, decimal>();
                dict[codigo] = valor;
                ObservacionesAuditoria = "MANUAL:" + Newtonsoft.Json.JsonConvert.SerializeObject(dict);
            }
            catch { }
        }

        public bool TieneModificacionesManuales()
        {
            if (string.IsNullOrEmpty(ObservacionesAuditoria) || !ObservacionesAuditoria.StartsWith("MANUAL:"))
                return false;
            try
            {
                string json = ObservacionesAuditoria.Substring(7);
                var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(json);
                return dict != null && dict.Count > 0;
            }
            catch { return false; }
        }

        public int CantidadCasillasModificadas()
        {
            if (string.IsNullOrEmpty(ObservacionesAuditoria) || !ObservacionesAuditoria.StartsWith("MANUAL:"))
                return 0;
            try
            {
                string json = ObservacionesAuditoria.Substring(7);
                var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(json);
                return dict != null ? dict.Count : 0;
            }
            catch { return 0; }
        }

        public decimal ObtenerCasillaOriginalSri(string codigo)
        {
            if (string.IsNullOrEmpty(codigo)) return 0m;
            codigo = codigo.Trim();
            if (!string.IsNullOrEmpty(DetalleCasillasJson))
            {
                try
                {
                    var parsed = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(DetalleCasillasJson);
                    if (parsed != null && parsed.TryGetValue(codigo, out decimal val))
                        return val;
                }
                catch { }
            }
            return ObtenerCasilla(codigo);
        }

        public void LimpiarModificacionesManuales()
        {
            if (!string.IsNullOrEmpty(ObservacionesAuditoria) && ObservacionesAuditoria.StartsWith("MANUAL:"))
            {
                ObservacionesAuditoria = null;
            }
            _mapaCasillas = null;
            CargarMapaCasillas();
            RecalcularTotalesPeriodo();
        }

        private void CargarMapaCasillas()
        {
            _mapaCasillas = new Dictionary<string, decimal>();

            if (!string.IsNullOrEmpty(DetalleCasillasJson))
            {
                try
                {
                    var parsed = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(DetalleCasillasJson);
                    if (parsed != null)
                    {
                        foreach (var kvp in parsed)
                        {
                            _mapaCasillas[kvp.Key] = kvp.Value;
                            switch (kvp.Key)
                            {
                                case "411": Dec411 = kvp.Value; break;
                                case "419": Dec419 = kvp.Value; break;
                                case "482": Dec482 = kvp.Value; break;
                                case "499": Dec499 = kvp.Value; break;
                                case "510": Dec510 = kvp.Value; break;
                                case "519": Dec519 = kvp.Value; break;
                                case "563": Dec563 = kvp.Value; break;
                                case "564": Dec564 = kvp.Value; break;
                                case "601": Dec601 = kvp.Value; break;
                                case "602": Dec602 = kvp.Value; break;
                                case "605": Dec605 = kvp.Value; break;
                                case "606": Dec606 = kvp.Value; break;
                                case "609": Dec609 = kvp.Value; break;
                                case "613": Dec613 = kvp.Value; break;
                                case "615": Dec615 = kvp.Value; break;
                                case "617": Dec617 = kvp.Value; break;
                                case "620": Dec620 = kvp.Value; break;
                            }
                        }
                    }
                }
                catch { }
            }

            if (!string.IsNullOrEmpty(ObservacionesAuditoria) && ObservacionesAuditoria.StartsWith("MANUAL:"))
            {
                try
                {
                    string json = ObservacionesAuditoria.Substring(7);
                    var dict = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, decimal>>(json);
                    if (dict != null)
                    {
                        foreach (var kvp in dict)
                        {
                            _mapaCasillas[kvp.Key] = kvp.Value;
                            switch (kvp.Key)
                            {
                                case "411": Dec411 = kvp.Value; break;
                                case "419": Dec419 = kvp.Value; break;
                                case "482": Dec482 = kvp.Value; break;
                                case "499": Dec499 = kvp.Value; break;
                                case "510": Dec510 = kvp.Value; break;
                                case "519": Dec519 = kvp.Value; break;
                                case "563": Dec563 = kvp.Value; break;
                                case "564": Dec564 = kvp.Value; break;
                                case "601": Dec601 = kvp.Value; break;
                                case "602": Dec602 = kvp.Value; break;
                                case "605": Dec605 = kvp.Value; break;
                                case "606": Dec606 = kvp.Value; break;
                                case "609": Dec609 = kvp.Value; break;
                                case "613": Dec613 = kvp.Value; break;
                                case "615": Dec615 = kvp.Value; break;
                                case "617": Dec617 = kvp.Value; break;
                                case "620": Dec620 = kvp.Value; break;
                            }
                        }
                    }
                }
                catch { }
            }
        }

        public void RecalcularTotalesPeriodo()
        {
            // Totales Ventas
            decimal v411 = ObtenerCasilla("411");
            decimal v412 = ObtenerCasilla("412");
            decimal v413 = ObtenerCasilla("413");
            decimal v415 = ObtenerCasilla("415");
            decimal v417 = ObtenerCasilla("417");
            decimal v418 = ObtenerCasilla("418");
            Dec419 = v411 + v412 + v413 + v415 + v417 + v418;
            EstablecerCasilla("419", Dec419);

            decimal v421 = ObtenerCasilla("421");
            decimal v422 = ObtenerCasilla("422");
            decimal v429 = v421 + v422;
            EstablecerCasilla("429", v429);

            // Liquidación
            Dec482 = v429 > 0 ? v429 : ObtenerCasilla("482");
            EstablecerCasilla("482", Dec482);
            decimal v483 = ObtenerCasilla("483");
            decimal v484 = Dec482;
            EstablecerCasilla("484", v484);
            Dec499 = v483 + v484;
            EstablecerCasilla("499", Dec499);

            // Adquisiciones
            decimal v510 = ObtenerCasilla("510");
            decimal v511 = ObtenerCasilla("511");
            decimal v533 = ObtenerCasilla("533");
            decimal v512 = ObtenerCasilla("512");
            decimal v513 = ObtenerCasilla("513");
            decimal v514 = ObtenerCasilla("514");
            decimal v515 = ObtenerCasilla("515");
            decimal v516 = ObtenerCasilla("516");
            decimal v517 = ObtenerCasilla("517");
            decimal v518 = ObtenerCasilla("518");
            Dec519 = v510 + v511 + v533 + v512 + v513 + v514 + v515 + v516 + v517 + v518;
            EstablecerCasilla("519", Dec519);

            decimal v520 = ObtenerCasilla("520");
            decimal v521 = ObtenerCasilla("521");
            decimal v534 = ObtenerCasilla("534");
            decimal v522 = ObtenerCasilla("522");
            decimal v523 = ObtenerCasilla("523");
            decimal v524 = ObtenerCasilla("524");
            decimal v525 = ObtenerCasilla("525");
            decimal v526 = ObtenerCasilla("526");
            decimal v527 = ObtenerCasilla("527");
            decimal v529 = v520 + v521 + v534 + v522 + v523 + v524 + v525 + v526 - v527;
            EstablecerCasilla("529", v529);

            // Proporcionalidad
            if (Dec419 > 0)
            {
                Dec563 = Math.Round((v411 + v412 + v415 + v417 + v418) / Dec419, 4);
            }
            else
            {
                Dec563 = 1.0000m;
            }
            EstablecerCasilla("563", Dec563);

            Dec564 = Math.Round(v529 * Dec563, 2);
            EstablecerCasilla("564", Dec564);

            // Resumen Impositivo
            if (Dec499 > Dec564)
            {
                Dec601 = Dec499 - Dec564;
                Dec602 = 0m;
            }
            else
            {
                Dec601 = 0m;
                Dec602 = Dec564 - Dec499;
            }
            EstablecerCasilla("601", Dec601);
            EstablecerCasilla("602", Dec602);
        }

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
    public class ArrastreDetalleRetencionIvaDto
    {
        public string CodigoRetencion { get; set; }
        public decimal BaseImponible { get; set; }
        public decimal PorcentajeRetencion { get; set; }
        public decimal ValorRetenido { get; set; }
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

        // Reglas Tributarias Especiales y Caducidad (Etapa 5)
        public string EstadoCaducidad { get; set; } // "VIGENTE", "CADUCADO", "POR_VERIFICAR"
        public string EstadoElegibilidad { get; set; } // "ELEGIBLE", "EN_MADURACION", "CADUCADO", "PENDIENTE_APROBACION", "NO_ELEGIBLE", "PENDIENTE_VERIFICACION"
        public DateTime? FechaLimiteLegal { get; set; }
        public DateTime FechaCalculoAntiguedad { get; set; }
        public string MotivoExclusionElegibilidad { get; set; }
        public string FundamentoReglaLegal { get; set; }
        public bool EsElegibleDevolucion
        {
            get
            {
                return EsAprobado && 
                       !AlertaCaducidad5Anios && 
                       !string.Equals(EstadoCaducidad, "CADUCADO", StringComparison.OrdinalIgnoreCase) &&
                       PeriodoFiscalAnio > 0 && 
                       PeriodoFiscalMes > 0 &&
                       ValorRetenidoTotal > 0;
            }
        }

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
        public bool ExisteEnPdf { get; set; }
        public decimal? ValorRetenidoXml { get; set; }
        public decimal? ValorRetenidoSri { get; set; }
        public decimal? ValorRetenidoPdf { get; set; }
        public string OrigenDato { get; set; } // "XML", "SRI_EXCEL", "SRI_TXT", "FISICO_MANUAL", "MAYOR"
        public decimal DiferenciaValorSriVsXml { get; set; }
        public string ObservacionConciliacion { get; set; }
        public string ObservacionesAuditoria { get; set; }
        public List<ArrastreDetalleRetencionIvaDto> DetallesRetencionIva { get; set; }
        public string IdentificacionReceptor { get; set; }
        public string NumeroDocumentoModificado { get; set; }

        public bool TieneImporteEconomicoDisponible
        {
            get { return ExisteEnXml || ExisteEnPdf || (ValorRetenidoSri.HasValue && ValorRetenidoSri.Value > 0m) || ValorRetenidoTotal > 0m; }
        }

        // Estados Separados: Conciliación Técnica vs Aprobación Asesor
        public string EstadoConciliacion { get; set; }
        public bool ConciliacionValidadaManualmente { get; set; }
        public int MovimientoCotejoId { get; set; }

        public bool TieneRespaldo
        {
            get { return ExisteEnXml || ExisteEnPdf || OrigenDato == "FISICO_MANUAL"; }
        }

        public bool EsSoporteAprobado
        {
            get { return EsAprobado && TieneRespaldo && EstadoConciliacion != EstadoConciliacionComprobante.PosibleDuplicado; }
        }

        public string FuentesRegistradas
        {
            get
            {
                var fuentes = new List<string>();
                if (ExisteEnLevantamientoSri) fuentes.Add("SRI");
                if (ExisteEnXml) fuentes.Add("XML");
                if (ExisteEnPdf) fuentes.Add("PDF");
                if (OrigenDato == "FISICO_MANUAL") fuentes.Add("Físico manual");
                return fuentes.Count > 0 ? string.Join(" + ", fuentes) : "Origen no registrado";
            }
        }

        public string EstadoAprobacion
        {
            get
            {
                if (string.Equals(EstadoAuditoria, EstadoAprobacionComprobante.Aprobado, StringComparison.OrdinalIgnoreCase))
                    return EstadoAprobacionComprobante.Aprobado;
                if (string.Equals(EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                    return EstadoAprobacionComprobante.Rechazado;
                return EstadoAprobacionComprobante.Pendiente;
            }
            set
            {
                if (!string.IsNullOrWhiteSpace(value))
                    EstadoAuditoria = value.Trim().ToUpperInvariant();
            }
        }

        public bool EsAprobado
        {
            get { return string.Equals(EstadoAuditoria, EstadoAprobacionComprobante.Aprobado, StringComparison.OrdinalIgnoreCase); }
        }

        public int? UsuarioAprobacionId { get; set; }
        public DateTime? FechaAprobacion { get; set; }
        public string JustificacionAprobacion { get; set; }

        public ArrastreComprobanteDto()
        {
            EsElectronico = true;
            EstadoAuditoria = EstadoAprobacionComprobante.Pendiente;
            EstadoConciliacion = EstadoConciliacionComprobante.PendienteRevision;
            FechaCarga = DateTime.Now;
        }
    }

    [Serializable]
    public class ResultadoAprobacionMasivaDto
    {
        public int TotalSeleccionados { get; set; }
        public int Aprobados { get; set; }
        public int OmitidosPorDiferencia { get; set; }
        public int OmitidosPorDuplicado { get; set; }
        public int OmitidosOtros { get; set; }
        public List<int> IdsAprobados { get; set; }
        public List<string> Mensajes { get; set; }

        public ResultadoAprobacionMasivaDto()
        {
            IdsAprobados = new List<int>();
            Mensajes = new List<string>();
        }
    }

    [Serializable]
    public class DetalleArchivoLoteDto
    {
        public string NombreArchivo { get; set; }
        public bool Exitoso { get; set; }
        public int ComprobantesExtraidos { get; set; }
        public int ComprobantesPersistidos { get; set; }
        public int Duplicados { get; set; }
        public int Incompletos { get; set; }
        public string Mensaje { get; set; }
        public string ClaveAcceso { get; set; }
        public string VersionEsquema { get; set; }
        public decimal TotalRetenidoIva { get; set; }
        public int Anio { get; set; }
        public int Mes { get; set; }
    }

    [Serializable]
    public class ResultadoLoteProcesamientoXmlDto
    {
        public int TotalArchivosRecibidos { get; set; }
        public int ArchivosProcesadosCorrectamente { get; set; }
        public int ComprobantesExtraidos { get; set; }
        public int ComprobantesPersistidos { get; set; }
        public int ArchivosInvalidos { get; set; }
        public int ComprobantesIncompletos { get; set; }
        public int DuplicadosDetectados { get; set; }
        public int ErroresProcesamiento { get; set; }
        public int RegistrosRequierenRevision { get; set; }
        public List<DetalleArchivoLoteDto> Detalles { get; set; }

        public ResultadoLoteProcesamientoXmlDto()
        {
            Detalles = new List<DetalleArchivoLoteDto>();
        }
    }

    [Serializable]
    public class ArrastreConciliacionTripartitaPeriodoDto
    {
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string NombrePeriodo { get; set; }
        public decimal ValorCasilla609 { get; set; }
        public bool Formulario104Cargado { get; set; }
        public decimal TotalRetencionesXml { get; set; }
        public int CantidadComprobantesXml { get; set; }
        public decimal TotalAprobadoFisico { get; set; }
        public decimal TotalRetencionesSri { get; set; }
        public int CantidadComprobantesSri { get; set; }
        public decimal DiferenciaXmlVs104 { get; set; }
        public decimal DiferenciaSriVs104 { get; set; }
        public decimal DiferenciaXmlVsSri { get; set; }
        public int TotalComprobantesConciliados { get; set; }
        public int TotalComprobantesConDiferencia { get; set; }
        public int TotalComprobantesSinRespaldo { get; set; }
        public int TotalComprobantesNoIncluidosListado { get; set; }
        public int TotalComprobantesPosibleDuplicado { get; set; }
        public int TotalComprobantesPendientes { get; set; }
        public string EstadoConciliacionPeriodo { get; set; }
        public string Observaciones { get; set; }
    }

    [Serializable]
    public class ArrastreCotejoComprobanteDto
    {
        public int? ComprobanteId { get; set; }
        public string ClaveAcceso { get; set; }
        public string RucEmisor { get; set; }
        public string RazonSocialEmisor { get; set; }
        public string NumeroComprobante { get; set; }
        public DateTime FechaEmision { get; set; }
        public int PeriodoFiscalAnio { get; set; }
        public int PeriodoFiscalMes { get; set; }
        public string PeriodoFiscalFormateado { get { return string.Format("{0:D2}/{1}", PeriodoFiscalMes, PeriodoFiscalAnio); } }
        public decimal ValorXml { get; set; }
        public decimal ValorSri { get; set; }
        public decimal DiferenciaValor { get; set; }
        public bool ExisteEnXml { get; set; }
        public bool ExisteEnSri { get; set; }
        public string EstadoConciliacion { get; set; }
        public string EstadoAprobacion { get; set; }
        public string Observaciones { get; set; }
        public bool EsJustificado { get; set; }
        public string Justificacion { get; set; }
    }

    [Serializable]
    public class ResultadoImportacionListadoSriDto
    {
        public bool EsExitoso { get; set; }
        public string Mensaje { get; set; }
        public int TotalLeidos { get; set; }
        public int ComprobantesNuevosPersistidos { get; set; }
        public int ComprobantesCoincidentesActualizados { get; set; }
        public int DuplicadosDetectados { get; set; }
        public int RegistrosInvalidos { get; set; }
        public int ComprobantesValidos { get; set; }
        public decimal TotalMontoRetenido { get; set; }
        public List<string> ColumnasDetectadas { get; set; }
        public List<string> PeriodosFiscalesIdentificados { get; set; }
        public List<string> Errores { get; set; }

        public ResultadoImportacionListadoSriDto()
        {
            ColumnasDetectadas = new List<string>();
            PeriodosFiscalesIdentificados = new List<string>();
            Errores = new List<string>();
        }
    }

    [Serializable]
    public class ResultadoExtraccionListadoSriDto
    {
        public List<ArrastreComprobanteDto> Comprobantes { get; set; }
        public int TotalFilasDetectadas { get; set; }
        public int ComprobantesValidos { get; set; }
        public int DuplicadosEnArchivo { get; set; }
        public int RegistrosConErrores { get; set; }
        public string CodificacionDetectada { get; set; }
        public string DelimitadorDetectado { get; set; }
        public List<string> ColumnasDetectadas { get; set; }
        public List<string> PeriodosIdentificados { get; set; }
        public List<string> Errores { get; set; }

        public ResultadoExtraccionListadoSriDto()
        {
            Comprobantes = new List<ArrastreComprobanteDto>();
            ColumnasDetectadas = new List<string>();
            PeriodosIdentificados = new List<string>();
            Errores = new List<string>();
        }
    }

    [Serializable]
    public class ResultadoConciliacionMultiFuenteDto
    {
        public int OrdenId { get; set; }
        public List<ArrastreConciliacionTripartitaPeriodoDto> Periodos { get; set; }
        public List<ArrastreCotejoComprobanteDto> Cotejos { get; set; }
        public int TotalXml { get; set; }
        public int TotalSri { get; set; }
        public int TotalConciliados { get; set; }
        public int TotalConDiferencias { get; set; }
        public int TotalSinRespaldo { get; set; }
        public int TotalNoIncluidosListado { get; set; }
        public int TotalPosiblesDuplicados { get; set; }
        public int TotalPendientesRevision { get; set; }
        public decimal MontoTotalXml { get; set; }
        public decimal MontoTotalSri { get; set; }
        public decimal MontoTotalDeclarado104 { get; set; }

        public ResultadoConciliacionMultiFuenteDto()
        {
            Periodos = new List<ArrastreConciliacionTripartitaPeriodoDto>();
            Cotejos = new List<ArrastreCotejoComprobanteDto>();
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
        public decimal TotalMontoCaducado { get; set; }
        public int TotalComprobantesElegibles { get; set; }
        public int TotalComprobantesEnMaduracion { get; set; }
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
        public const string Opcional = "OPCIONAL";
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
        public string Observaciones { get; set; }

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
        public string HashFuentes { get; set; }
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

    [Serializable]
    public class ArrastreMayorMovimientoClasificadoDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int Anio { get; set; }
        public int Mes { get; set; }
        public string TipoMayor { get; set; }
        public string CodigoCuenta { get; set; }
        public string NombreCuenta { get; set; }
        public DateTime Fecha { get; set; }
        public string Asiento { get; set; }
        public string Referencia { get; set; }
        public string Concepto { get; set; }
        public string Clasificacion { get; set; }
        public decimal Debito { get; set; }
        public decimal Credito { get; set; }
        public decimal SaldoPosterior { get; set; }
        public bool IncluidoEnRetencionesIva { get; set; }
        public string Motivo { get; set; }
        public string EstadoRevision { get; set; } // "VALIDO", "DUPLICADO_OMITIDO", "REVISION_CONFLICTO"
        public string ArchivoOrigen { get; set; }
        public string HashMovimiento { get; set; }
    }

    [Serializable]
    public class ArrastreMayorIncorporacionResultadoDto
    {
        public int Incorporados { get; set; }
        public int OmitidosDuplicadoArchivo { get; set; }
        public int OmitidosDuplicadoAsiento { get; set; }
        public int EnviadosRevision { get; set; }
        public int PeriodosConsolidados { get; set; }
        public List<string> DetallesRevision { get; set; }

        public ArrastreMayorIncorporacionResultadoDto()
        {
            DetallesRevision = new List<string>();
        }
    }

    [Serializable]
    public class ArrastreMayorCuentaDetectadaDto
    {
        public int Indice { get; set; }
        public string HojaOrigen { get; set; }
        public string CodigoCuenta { get; set; }
        public string NombreCuenta { get; set; }
        public string RubroSugerido { get; set; }
        public string RubroConfirmado { get; set; }
        public string NivelCerteza { get; set; } // "INEQUIVOCA", "PROBABLE", "AMBIGUA"
        public string JustificacionCerteza { get; set; }
        public string ObservacionesAuditoria { get; set; }
        public List<ArrastreDetalleRetencionIvaDto> DetallesRetencionIva { get; set; }
        public int CantidadMovimientos { get; set; }
        public int CantidadPeriodos { get; set; }
        public string PeriodosResumen { get; set; }
        public decimal TotalDebitos { get; set; }
        public decimal TotalCreditos { get; set; }
        public decimal SaldoFinal { get; set; }
        public bool EstaEnRangoOrden { get; set; }
        public bool ConfirmadaPorAsesor { get; set; }
        public bool EsAuxiliarRetenciones { get; set; }
        public string ArchivoOrigen { get; set; }
        public List<ArrastreCuentaMayorDto> MovimientosMensuales { get; set; }
        public List<ArrastreMayorMovimientoClasificadoDto> MovimientosClasificados { get; set; }
        public List<string> MuestraFilas { get; set; }

        public ArrastreMayorCuentaDetectadaDto()
        {
            MovimientosMensuales = new List<ArrastreCuentaMayorDto>();
            MovimientosClasificados = new List<ArrastreMayorMovimientoClasificadoDto>();
            MuestraFilas = new List<string>();
        }
    }

    [Serializable]
    public class ArrastreMayorPreviewResultadoDto
    {
        public string NombreArchivo { get; set; }
        public string FormatoDetectado { get; set; } // "XLSX", "XLSM", "XLS_LEGACY", "CSV", "PDF_DIGITAL", "PDF_ESCANEADO", "DESCONOCIDO"
        public string TipoDocumentoDetalle { get; set; }
        public decimal NivelConfianzaExtraccion { get; set; }
        public bool EsPdfEscaneado { get; set; }
        public string MensajeValidacion { get; set; }
        public bool EsExitoso { get; set; }
        public List<string> HojasDetectadas { get; set; }
        public List<ArrastreMayorCuentaDetectadaDto> CuentasDetectadas { get; set; }
        public List<string> ColumnasMapeadas { get; set; }
        public int TotalFilasLeidas { get; set; }
        public int TotalFilasRechazadas { get; set; }
        public string MotivoRechazoFilas { get; set; }

        public ArrastreMayorPreviewResultadoDto()
        {
            HojasDetectadas = new List<string>();
            CuentasDetectadas = new List<ArrastreMayorCuentaDetectadaDto>();
            ColumnasMapeadas = new List<string>();
            NivelConfianzaExtraccion = 100m;
        }
    }

    [Serializable]
    public class ArrastreConsolidacionDto
    {
        public int VentaId { get; set; }
        public int OrdenId { get; set; }
        public int ServicioId { get; set; }
        public string DescripcionServicio { get; set; }
        public string RucContribuyente { get; set; }
        public string RazonSocialContribuyente { get; set; }
        public string TipoPersona { get; set; } // "Persona Natural", "Persona Jurídica (Empresa)"
        public bool ObligadoContabilidad { get; set; }

        public int CantidadPeriodos { get; set; }
        public string PeriodoDesde { get; set; }
        public string PeriodoHasta { get; set; }

        public decimal TotalVentasDeclaradas { get; set; }
        public decimal TotalComprasDeclaradas { get; set; }
        public decimal TotalCasilla609 { get; set; }
        public decimal TotalRetencionesXml { get; set; }
        public decimal TotalRetencionesSriListado { get; set; }
        public decimal TotalRetencionesAprobadas { get; set; }
        public decimal TotalRetencionesPendientes { get; set; }
        public decimal TotalRetencionesRechazadas { get; set; }
        public decimal TotalRetencionesCaducadas { get; set; }
        public decimal TotalRetencionesElegibles { get; set; }

        public decimal SaldoInicialAdquisiciones { get; set; }
        public decimal SaldoInicialRetenciones { get; set; }
        public decimal SaldoFinalAdquisiciones615 { get; set; }
        public decimal SaldoFinalRetenciones617 { get; set; }
        public decimal SaldoFinalAuditado { get; set; }
        public decimal CreditoElegibleArt69 { get; set; }

        public int CantidadComprobantesTotal { get; set; }
        public int CantidadComprobantesAprobados { get; set; }
        public int CantidadComprobantesPendientes { get; set; }
        public int CantidadComprobantesRechazados { get; set; }
        public int CantidadComprobantesCaducados { get; set; }
        public int CantidadComprobantesElegibles { get; set; }
        public int CantidadComprobantesEnMaduracion { get; set; }

        public int CantidadPeriodosConciliados { get; set; }
        public int CantidadPeriodosConDiferencia { get; set; }
        public List<ArrastreConciliacionPeriodoDto> ConciliacionesMensuales { get; set; }

        public string EstadoValidacionCierre { get; set; } // "LISTO_PARA_GENERAR", "REQUIERE_REVISION", "BLOQUEADO"
        public List<string> AdvertenciasValidacion { get; set; }
        public List<string> BloqueosValidacion { get; set; }

        public bool EsCerrado { get; set; }
        public DateTime? FechaCierre { get; set; }
        public string UsuarioCierre { get; set; }
        public string ObservacionesCierre { get; set; }
        public string HashControlExpediente { get; set; }

        public List<ArrastreDocumentoExpedienteDto> DocumentosExpediente { get; set; }

        public ArrastreConsolidacionDto()
        {
            ConciliacionesMensuales = new List<ArrastreConciliacionPeriodoDto>();
            AdvertenciasValidacion = new List<string>();
            BloqueosValidacion = new List<string>();
            DocumentosExpediente = new List<ArrastreDocumentoExpedienteDto>();
            EstadoValidacionCierre = "BLOQUEADO";
        }
    }

    [Serializable]
    public class ArrastreCierreExpedienteDto
    {
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public bool EsCerrado { get; set; }
        public DateTime? FechaCierre { get; set; }
        public int UsuarioCierreId { get; set; }
        public string UsuarioCierreNombre { get; set; }
        public string ObservacionesCierre { get; set; }
        public string HashControlConsolidado { get; set; }
        public string EstadoValidacion { get; set; }
        public List<string> Advertencias { get; set; }
        public List<string> Bloqueos { get; set; }

        public ArrastreCierreExpedienteDto()
        {
            Advertencias = new List<string>();
            Bloqueos = new List<string>();
            EsCerrado = false;
        }
    }

    [Serializable]
    public class ArrastreDocumentoExpedienteDto
    {
        public int Id { get; set; }
        public string TipoDocumento { get; set; } // "XML_RETENCIONES", "LISTADO_SRI", "FORMULARIO_104", "MAYOR_CONTABLE", "REPORTE_CONSOLIDADO", "LISTADO_OFICIAL_RETENCIONES", "BORRADOR_SOLICITUD"
        public string Descripcion { get; set; }
        public string NombreArchivo { get; set; }
        public DateTime FechaAsociacion { get; set; }
        public string Estado { get; set; } // "DISPONIBLE", "PENDIENTE", "GENERADO"
        public string Formato { get; set; } // "XML", "XLSX", "CSV", "PDF"
        public int CantidadRegistros { get; set; }
        public decimal MontoTotalAsociado { get; set; }

        public ArrastreDocumentoExpedienteDto()
        {
            FechaAsociacion = DateTime.Now;
            Estado = "DISPONIBLE";
        }
    }

    [Serializable]
    public class ArrastreSolicitudParametrosDto
    {
        public string Ciudad { get; set; }
        public string Parroquia { get; set; }
        public string Barrio { get; set; }
        public string Sector { get; set; }
        public string CallePrincipal { get; set; }
        public string Interseccion { get; set; }
        public string CasaNumero { get; set; }
        public string Edificio { get; set; }
        public string ReferenciaUbicacion { get; set; }
        public string Telefono { get; set; }
        public string Celular { get; set; }
        public string Email { get; set; }
        public string ExplicacionNoCompensacion { get; set; }
        public string FormaReintegro { get; set; } // "NOTA_CREDITO", "ACREDITACION_CUENTA"
        public string InstitucionFinanciera { get; set; }
        public string NumeroCuenta { get; set; }
        public string TipoCuenta { get; set; } // "CORRIENTE", "AHORROS"
        public string TitularCuenta { get; set; }
        public string IdentificacionTitular { get; set; }
        public string AsesorAclaracionesNombre { get; set; }
        public string AsesorAclaracionesTelefono { get; set; }
        public string AsesorAclaracionesCelular { get; set; }
        public string AsesorAclaracionesEmail { get; set; }

        public string RucSujetoPasivo { get; set; }
        public string RazonSocial { get; set; }
        public string RucContador { get; set; }
        public string NombreContador { get; set; }
        public string CedulaRepresentante { get; set; }
        public string NombreRepresentante { get; set; }
        public string Direccion { get; set; }
        public DateTime? FechaPresentacion { get; set; }
        public decimal MontoSolicitado { get; set; }
        public string MontoSolicitadoLetras { get; set; }
        public string PeriodoDesdeMes { get; set; }
        public string PeriodoDesdeAnio { get; set; }
        public string PeriodoHastaMes { get; set; }
        public string PeriodoHastaAnio { get; set; }

        public string BancoNombre
        {
            get { return InstitucionFinanciera; }
            set { InstitucionFinanciera = value; }
        }

        public string BancoTipoCuenta
        {
            get { return TipoCuenta; }
            set { TipoCuenta = value; }
        }

        public string BancoNumeroCuenta
        {
            get { return NumeroCuenta; }
            set { NumeroCuenta = value; }
        }

        public ArrastreSolicitudParametrosDto()
        {
            Ciudad = "Quito";
            Parroquia = "Bellavista";
            Barrio = "Bellavista";
            Sector = "Bellavista";
            CallePrincipal = "Av. Eloy Alfaro";
            Interseccion = "6 de Diciembre";
            CasaNumero = string.Empty;
            Edificio = "Monasterio Plaza Piso 6 Ofic. 625";
            ReferenciaUbicacion = "Edificio esquinero de color naranja diagonal al CNE";
            Telefono = "06040959";
            Celular = "0998771928";
            Email = "mpincay@numerosasesores.com";
            Direccion = "Av. Eloy Alfaro";
            FormaReintegro = "NOTA_CREDITO";
            TipoCuenta = "CORRIENTE";
            FechaPresentacion = DateTime.Today;
            ExplicacionNoCompensacion = "Debido a la estructura de costos y compras gravadas con tarifa positiva, sumado a la retención recurrente de IVA por agentes de retención en proporción superior al impuesto causado, el saldo acumulado no podrá ser compensado dentro de los seis meses inmediatos siguientes, configurando la presunción legal del Art. 69 de la Ley de Régimen Tributario Interno.";
        }
    }

    [Serializable]
    public class ArrastreCartaCdParametrosDto
    {
        public string Ciudad { get; set; }
        public string MarcaMedio { get; set; }
        public string TipoMedio { get; set; }
        public string SerieMedio { get; set; }
        public string DescripcionTramite { get; set; }
        public string RucSujetoPasivo { get; set; }
        public string RazonSocial { get; set; }
        public string CedulaRepresentante { get; set; }
        public string NombreRepresentante { get; set; }
        public string RucContador { get; set; }
        public string NombreContador { get; set; }
        public DateTime? Fecha { get; set; }

        public string MarcaCd
        {
            get { return MarcaMedio; }
            set { MarcaMedio = value; }
        }

        public string TipoCd
        {
            get { return TipoMedio; }
            set { TipoMedio = value; }
        }

        public string SerieCd
        {
            get { return SerieMedio; }
            set { SerieMedio = value; }
        }

        public ArrastreCartaCdParametrosDto()
        {
            Ciudad = "Guayaquil";
            MarcaMedio = "Maxell";
            TipoMedio = "CD-R";
            SerieMedio = "";
            Fecha = DateTime.Today;
        }
    }

    [Serializable]
    public class ArrastreArchivoInventarioDto
    {
        public int Id { get; set; }
        public string TipoDocumento { get; set; }
        public string Descripcion { get; set; }
        public string NombreArchivo { get; set; }
        public string Formato { get; set; }
        public string RutaFisica { get; set; }
        public long TamanoBytes { get; set; }
        public string HashMd5 { get; set; }
        public bool ExisteEnDisco { get; set; }
        public bool ExisteFisicamente
        {
            get { return ExisteEnDisco; }
            set { ExisteEnDisco = value; }
        }
        public bool IncluirEnCd { get; set; }
        public DateTime? FechaModificacion { get; set; }

        public string TamanoFormateado
        {
            get
            {
                if (TamanoBytes <= 0) return "0 KB";
                if (TamanoBytes < 1024) return TamanoBytes + " B";
                if (TamanoBytes < 1048576) return (TamanoBytes / 1024.0).ToString("F1") + " KB";
                return (TamanoBytes / 1048576.0).ToString("F2") + " MB";
            }
        }

        public ArrastreArchivoInventarioDto()
        {
            IncluirEnCd = true;
            HashMd5 = string.Empty;
        }
    }

    [Serializable]
    public class DetalleArchivoCarga104
    {
        public string NombreArchivo { get; set; }
        public long TamanoBytes { get; set; }
        public string Estado { get; set; } // "PROCESADO", "DUPLICADO_IDENTICO", "SUSTITUTIVA_VIGENTE", "CONFLICTO_NO_RESUELTO", "FORMATO_INVALIDO", "ARCHIVO_DANADO", "RUC_NO_COINCIDE", "PERIODO_NO_IDENTIFICABLE", "NO_VALIDO_SEMESTRAL"
        public string PeriodoFiscal { get; set; }
        public string Periodicidad { get; set; }
        public string TipoDeclaracion { get; set; }
        public string NumeroFormulario { get; set; }
        public string Mensaje { get; set; }
        public bool EsValidoParaIncorporar { get; set; }
    }

    [Serializable]
    public class Arrastre104IncorporacionResultadoDto
    {
        public int Nuevos { get; set; }
        public int SustitucionesVigentes { get; set; }
        public int OmitidosDuplicados { get; set; }
        public int ConflictosNoResueltos { get; set; }
        public List<string> MensajesConflicto { get; set; }
        public List<string> MensajesDetalle { get; set; }
        public List<ArrastrePeriodoDto> PeriodosVigentes { get; set; }

        public Arrastre104IncorporacionResultadoDto()
        {
            MensajesConflicto = new List<string>();
            MensajesDetalle = new List<string>();
            PeriodosVigentes = new List<ArrastrePeriodoDto>();
        }
    }
}
