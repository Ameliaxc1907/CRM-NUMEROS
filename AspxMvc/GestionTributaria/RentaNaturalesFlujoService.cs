using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Web.Hosting;
using Newtonsoft.Json;

namespace AspxMvc.GestionTributaria
{
    public sealed class ClasificacionContableNaturalDto
    {
        public int OrdenId { get; set; }
        public bool ObligadoContabilidad { get; set; }
        public string FormularioTipo { get; set; } // 102A | 102
        public string RegimenTributario { get; set; } // GENERAL | RIMPE_EMPRENDEDOR | RELACION_DEPENDENCIA | MIXTO
        public string MotivoReclamo { get; set; } // PAGO_EXCESO | PAGO_INDEBIDO
        public string ActividadEconomica { get; set; }
        public decimal? CapitalPropio { get; set; }
        public decimal? IngresosBrutosAnuales { get; set; }
        public decimal? CostosGastosAnuales { get; set; }
        public bool SugeridoObligadoRLRTI { get; set; }
        public string MotivoSugerenciaRLRTI { get; set; }
        public string ObservacionClasificacion { get; set; }
        public bool ConfirmadoPorAnalista { get; set; }
        public int? UsuarioConfirmaId { get; set; }
        public string UsuarioConfirmaNombre { get; set; }
        public DateTime? FechaConfirmacionUtc { get; set; }

        public ClasificacionContableNaturalDto()
        {
            FormularioTipo = "102A";
            RegimenTributario = "GENERAL";
            MotivoReclamo = "PAGO_EXCESO";
            MotivoSugerenciaRLRTI = "No supera los umbrales del Art. 37 del RALRTI.";
        }
    }

    public sealed class ValidacionNaturalPeriodoDto
    {
        public int AnioFiscal { get; set; }
        public decimal ImpuestoCausadoBruto { get; set; }
        public decimal RebajaGastosPersonales { get; set; }
        public decimal ExoneracionesLeyes { get; set; }
        public decimal ImpuestoCausadoNeto { get; set; }
        public decimal RetencionesGenerales { get; set; }
        public decimal RetencionesDependencia { get; set; }
        public decimal OtrosCreditosRetencion { get; set; }
        public decimal RetencionesDeclaradas { get; set; }
        public decimal RetencionesComprobantes { get; set; }
        public decimal RetencionesRdep { get; set; }
        public decimal RetencionesMayor { get; set; }
        public decimal RetencionesSustentadas { get; set; }
        public decimal CreditoAniosAntDeclarado { get; set; }
        public decimal CreditoAniosAntSustentado { get; set; }
        public decimal CreditoIsdDeclarado { get; set; }
        public decimal AnticiposPagados { get; set; }
        public decimal TotalCreditosSustentados { get; set; }
        public decimal SaldoFavorDeclarado { get; set; }
        public decimal SaldoFavorCalculado { get; set; }
        public decimal SaldoFavorVerificado { get; set; }
        public decimal ValorPotencialReclamable { get; set; }
        public string TipoSaldoResultado { get; set; } // PAGO_EXCESO | PAGO_INDEBIDO | SIN_SALDO_RECLAMABLE
        public decimal DiferenciaRetenciones { get { return RetencionesDeclaradas - RetencionesSustentadas; } }
        public List<string> Alertas { get; private set; }

        public ValidacionNaturalPeriodoDto()
        {
            Alertas = new List<string>();
            TipoSaldoResultado = "SIN_SALDO_RECLAMABLE";
        }
    }

    public sealed class TipoDocNaturalRentaDef
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; } // PRINCIPAL | COMPLEMENTARIA
        public string Ambito { get; set; } // LEGAL_ADMIN | CONTABLE_TRIBUTARIO | EXPEDIENTE_SRI
        public bool PorEjercicio { get; set; }
        public bool ObligatorioNoObligado { get; set; }
        public bool ObligatorioObligado { get; set; }
        public bool SoloObligadoContabilidad { get; set; }
        public bool SoloNoObligado { get; set; }

        public bool AplicaACondicion(bool obligado)
        {
            if (SoloObligadoContabilidad && !obligado) return false;
            if (SoloNoObligado && obligado) return false;
            return true;
        }

        public bool EsObligatorio(bool obligado)
        {
            return obligado ? ObligatorioObligado : ObligatorioNoObligado;
        }

        public TipoDocContableRentaDef ToContableDef(bool obligado)
        {
            return new TipoDocContableRentaDef
            {
                Codigo = Codigo,
                Nombre = Nombre,
                Categoria = Categoria,
                Ambito = Ambito,
                PorEjercicio = PorEjercicio,
                ObligatorioPorDefecto = EsObligatorio(obligado)
            };
        }
    }

    /// <summary>
    /// Servicio independiente para el análisis documental, clasificación contable (RALRTI Art. 37),
    /// validación tributaria y cierre de Reclamo de Renta Personas Naturales (servicio 69).
    /// </summary>
    public static class RentaNaturalesFlujoService
    {
        // Umbrales vigentes RALRTI Art. 37 para obligatoriedad de llevar contabilidad
        public const decimal UmbralCapitalPropio = 180000m;
        public const decimal UmbralIngresosBrutos = 300000m;
        public const decimal UmbralCostosGastos = 240000m;

        public const string RegimenGeneral = "GENERAL";
        public const string RegimenRimpeEmprendedor = "RIMPE_EMPRENDEDOR";
        public const string RegimenRelacionDependencia = "RELACION_DEPENDENCIA";
        public const string RegimenMixto = "MIXTO";

        public const string MotivoPagoExceso = "PAGO_EXCESO";
        public const string MotivoPagoIndebido = "PAGO_INDEBIDO";

        public static readonly IReadOnlyList<TipoDocNaturalRentaDef> CatalogoDocumentos = new List<TipoDocNaturalRentaDef>
        {
            // Pestaña 2: Documentación y Validación (LEGAL_ADMIN)
            new TipoDocNaturalRentaDef { Codigo = "CERTIFICADO_DOC", Nombre = "Carta de certificación de documentación (Word generado)", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoLegalAdmin, PorEjercicio = false, ObligatorioNoObligado = true, ObligatorioObligado = true },
            new TipoDocNaturalRentaDef { Codigo = "CERTIFICADO_DOC_FIRMADO", Nombre = "Carta de certificación firmada por el contribuyente (PDF)", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoLegalAdmin, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "CEDULA_PAPELETA", Nombre = "Cédula de ciudadanía / identidad y certificado de votación", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoLegalAdmin, PorEjercicio = false, ObligatorioNoObligado = true, ObligatorioObligado = true },
            new TipoDocNaturalRentaDef { Codigo = "CERT_BANCARIA", Nombre = "Certificación bancaria de cuenta activa registrada en el SRI", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoLegalAdmin, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "PODER_REPRESENTACION", Nombre = "Poder o autorización de representación de terceros", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoLegalAdmin, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "CARNET_DISCAPACIDAD", Nombre = "Documento habilitante de discapacidad / tercera edad (si aplica)", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoLegalAdmin, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false },

            // Pestaña 3: Análisis Tributario y Respaldos (CONTABLE_TRIBUTARIO)
            new TipoDocNaturalRentaDef { Codigo = "COMPROBANTES_RETENCION", Nombre = "Listado y soportes de comprobantes de retención en la fuente", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = true, ObligatorioObligado = true },
            new TipoDocNaturalRentaDef { Codigo = "CERTIFICADO_RDEP", Nombre = "Formulario 107 / Certificado de retenciones en relación de dependencia", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "ANEXO_GASTOS_PERSONALES", Nombre = "Anexo de Gastos Personales y respaldos (cuando aplica casillero 828)", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "REGISTRO_INGRESOS_EGRESOS", Nombre = "Registro de ingresos y egresos (no obligados con actividad económica)", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = false, SoloNoObligado = true },
            new TipoDocNaturalRentaDef { Codigo = "SOPORTES_PAGO_INDEBIDO", Nombre = "Comprobantes de pago / justificación de pago indebido o crédito arrastrado", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false },

            // Exclusivos para Personas Naturales Obligadas a Llevar Contabilidad
            new TipoDocNaturalRentaDef { Codigo = "MAYOR_RETENCIONES_IR", Nombre = "Libro mayor de cuentas de retenciones en la fuente de IR", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = true, SoloObligadoContabilidad = true },
            new TipoDocNaturalRentaDef { Codigo = "MAYOR_CREDITO_ANT", Nombre = "Libro mayor de crédito tributario de años anteriores", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = false, SoloObligadoContabilidad = true },
            new TipoDocNaturalRentaDef { Codigo = "ESTADO_SITUACION", Nombre = "Estado de situación financiera", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = true, SoloObligadoContabilidad = true },
            new TipoDocNaturalRentaDef { Codigo = "ESTADO_RESULTADOS", Nombre = "Estado de resultados", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = true, SoloObligadoContabilidad = true },
            new TipoDocNaturalRentaDef { Codigo = "CERTIFICACION_CONTADOR", Nombre = "Certificación de contador público autorizado (cuando corresponda)", Categoria = "COMPLEMENTARIA", Ambito = RentaEmpresasFlujoService.AmbitoContableTributario, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false, SoloObligadoContabilidad = true },

            // Pestaña 4: Expediente Definitivo SRI (EXPEDIENTE_SRI)
            new TipoDocNaturalRentaDef { Codigo = "ESCRITO_INICIAL_RENTA", Nombre = "Solicitud de devolución / Escrito inicial de Impuesto a la Renta (Word)", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoExpedienteFinal, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "ESCRITO_INICIAL_FIRMADO", Nombre = "Solicitud de devolución firmada por el contribuyente", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoExpedienteFinal, PorEjercicio = true, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "CARTA_CD_SRI", Nombre = "Carta CD de certificación y responsabilidad digital (Word)", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoExpedienteFinal, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false },
            new TipoDocNaturalRentaDef { Codigo = "LISTADO_MD5_EXCEL", Nombre = "Listado de documentos digitales y códigos MD5 (Excel)", Categoria = "PRINCIPAL", Ambito = RentaEmpresasFlujoService.AmbitoExpedienteFinal, PorEjercicio = false, ObligatorioNoObligado = false, ObligatorioObligado = false }
        };

        public static IReadOnlyList<TipoDocNaturalRentaDef> ObtenerCatalogoLegalAdmin(bool obligadoContabilidad)
        {
            return CatalogoDocumentos
                .Where(d => d.Ambito == RentaEmpresasFlujoService.AmbitoLegalAdmin && d.AplicaACondicion(obligadoContabilidad))
                .ToList();
        }

        public static IReadOnlyList<TipoDocNaturalRentaDef> ObtenerCatalogoTributario(bool obligadoContabilidad)
        {
            return CatalogoDocumentos
                .Where(d => d.Ambito == RentaEmpresasFlujoService.AmbitoContableTributario && d.AplicaACondicion(obligadoContabilidad))
                .ToList();
        }

        public static ContextoOrdenRentaFlujoDto CargarContextoOrden(int ventaId, int usuarioId)
        {
            if (ventaId <= 0) throw new InvalidOperationException("Identificador de venta no válido.");

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                var venta = HistorialDevueltasService.CargarVenta(db, ventaId);
                OrdenesDevolucionesGestionService.Autorizar(db, venta, usuarioId, "ANALISIS");
            }

            ContextoOrdenRentaFlujoDto ctx = null;
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            using (var cmd = new SqlCommand(@"
                SELECT TOP (1)
                    od.Id AS OrdenId,
                    od.VentaId,
                    v.idCliente AS ClienteId,
                    ISNULL(v.idServicio, 0) AS ServicioId,
                    ISNULL(c.numeroIdentificacion, '') AS Ruc,
                    ISNULL(c.nombreRazonSocial, '') AS RazonSocial,
                    ISNULL(v.proceso, '') AS Proceso,
                    ISNULL(od.Estado, '') AS EstadoOrden,
                    ISNULL(g.Etapa, '') AS Etapa,
                    ISNULL(u.usu_nombre, '') AS AnalistaNombre
                FROM dbo.GTORDENESDEVOLUCIONES od WITH (NOLOCK)
                INNER JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = od.VentaId
                LEFT JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = v.idCliente
                LEFT JOIN dbo.GTOrdenDevolucionGestion g WITH (NOLOCK) ON g.OrdenId = od.Id
                LEFT JOIN dbo.Usuario u WITH (NOLOCK) ON u.usu_secuencial = COALESCE(g.ResponsableAnalisisId, od.ActualizadoPor, v.asignacionUsuario)
                WHERE od.VentaId = @ventaId
                ORDER BY od.Id DESC", cn))
            {
                cmd.Parameters.Add("@ventaId", SqlDbType.Int).Value = ventaId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    if (rd.Read())
                    {
                        ctx = new ContextoOrdenRentaFlujoDto
                        {
                            OrdenId = rd.GetInt32(0),
                            VentaId = rd.GetInt32(1),
                            ClienteId = rd.IsDBNull(2) ? 0 : rd.GetInt32(2),
                            ServicioId = rd.GetInt32(3),
                            Ruc = rd.GetString(4).Trim(),
                            RazonSocial = rd.GetString(5).Trim(),
                            Proceso = rd.GetString(6).Trim(),
                            EstadoOrden = rd.GetString(7).Trim(),
                            Etapa = rd.GetString(8).Trim(),
                            AnalistaNombre = rd.GetString(9).Trim()
                        };
                    }
                }
            }

            if (ctx == null)
                throw new InvalidOperationException("No se encontró una orden de devolución asociada a la venta #" + ventaId + ".");
            if (ctx.ServicioId != OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId)
                throw new InvalidOperationException("Esta vista especializada aplica exclusivamente a Reclamo de Renta Personas Naturales (servicio 69).");

            ctx.Periodos.AddRange(ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaId));
            return ctx;
        }

        public static void EvaluarObligatoriedadRLRTI(ClasificacionContableNaturalDto dto)
        {
            if (dto == null) return;
            var motivos = new List<string>();
            if (dto.CapitalPropio.HasValue && dto.CapitalPropio.Value > UmbralCapitalPropio)
                motivos.Add("Capital propio ($ " + dto.CapitalPropio.Value.ToString("N2", CultureInfo.InvariantCulture) + ") supera $ 180,000.00");
            if (dto.IngresosBrutosAnuales.HasValue && dto.IngresosBrutosAnuales.Value > UmbralIngresosBrutos)
                motivos.Add("Ingresos brutos ($ " + dto.IngresosBrutosAnuales.Value.ToString("N2", CultureInfo.InvariantCulture) + ") superan $ 300,000.00");
            if (dto.CostosGastosAnuales.HasValue && dto.CostosGastosAnuales.Value > UmbralCostosGastos)
                motivos.Add("Costos y gastos ($ " + dto.CostosGastosAnuales.Value.ToString("N2", CultureInfo.InvariantCulture) + ") superan $ 240,000.00");

            dto.SugeridoObligadoRLRTI = motivos.Count > 0;
            dto.MotivoSugerenciaRLRTI = motivos.Count > 0
                ? "Obligado según Art. 37 RALRTI: " + string.Join("; ", motivos) + "."
                : "No obligado según Art. 37 RALRTI (no supera capital > $180,000, ingresos > $300,000 ni costos/gastos > $240,000).";
        }

        private static string RutaClasificacion(int ordenId, string raizAplicacion)
        {
            string baseDir = !string.IsNullOrWhiteSpace(raizAplicacion)
                ? raizAplicacion
                : (HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory);
            string dir = Path.Combine(baseDir, "Documentos", "OrdenesDevoluciones", ordenId.ToString(CultureInfo.InvariantCulture), "RENTA_NATURALES");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "clasificacion.json");
        }

        public static ClasificacionContableNaturalDto ObtenerClasificacion(int ordenId, string raizAplicacion, MatrizAnalisisRentaDto matriz = null)
        {
            ClasificacionContableNaturalDto dto = null;
            if (ordenId > 0)
            {
                string ruta = RutaClasificacion(ordenId, raizAplicacion);
                if (File.Exists(ruta))
                {
                    try { dto = JsonConvert.DeserializeObject<ClasificacionContableNaturalDto>(File.ReadAllText(ruta)); }
                    catch { dto = null; }
                }
            }

            if (dto == null)
            {
                dto = new ClasificacionContableNaturalDto { OrdenId = ordenId };
                // Inferencia inicial segura desde declaraciones ya cargadas (sin asumir obligatoriedad por tener RUC)
                if (matriz != null && matriz.DocumentosPorAnio.Count > 0)
                {
                    bool tieneF102Obligado = matriz.DocumentosPorAnio.Values.Any(d =>
                        !string.IsNullOrWhiteSpace(d.TipoFormulario)
                        && d.TipoFormulario.IndexOf("102A", StringComparison.OrdinalIgnoreCase) < 0
                        && d.TipoFormulario.IndexOf("Obligadas", StringComparison.OrdinalIgnoreCase) >= 0);
                    dto.ObligadoContabilidad = tieneF102Obligado;
                    dto.FormularioTipo = tieneF102Obligado ? "102" : "102A";
                }
            }

            // Recuperacion automatica de Regimen Tributario y Actividad Economica si faltan
            if (matriz != null && matriz.Filas != null && (string.IsNullOrWhiteSpace(dto.RegimenTributario) || dto.RegimenTributario == "GENERAL"))
            {
                decimal ValCas(string cas)
                {
                    var fila = matriz.Filas.FirstOrDefault(f => f.Casillero == cas);
                    return fila != null ? fila.PorAnio.Values.Sum(c => c != null ? (c.ValorAjustado ?? c.ValorDeclarado ?? 0m) : 0m) : 0m;
                }
                decimal rimpe = ValCas("063");
                decimal retDep = ValCas("846");
                decimal retGen = ValCas("845");
                if (rimpe > 0m && retDep > 0m) dto.RegimenTributario = "MIXTO";
                else if (rimpe > 0m) dto.RegimenTributario = "RIMPE_EMPRENDEDOR";
                else if (retDep > 0m && retGen == 0m) dto.RegimenTributario = "RELACION_DEPENDENCIA";
            }

            if (ordenId > 0 && string.IsNullOrWhiteSpace(dto.ActividadEconomica))
            {
                try
                {
                    using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
                    using (var cmd = new SqlCommand(@"
SELECT TOP 1 COALESCE(NULLIF(LTRIM(RTRIM(c.actividadEconomica)), ''), NULLIF(LTRIM(RTRIM(c.actividadContribuyente)), ''), '')
FROM GTORDENESDEVOLUCIONES od
INNER JOIN GTCLIENTESSERVICIOS cs ON cs.sec = od.VentaId
INNER JOIN CLIENTES c ON c.codCliente = cs.idCliente
WHERE od.Id = @oid;", cn))
                    {
                        cmd.Parameters.Add("@oid", SqlDbType.Int).Value = ordenId;
                        cn.Open();
                        object val = cmd.ExecuteScalar();
                        if (val != null && val != DBNull.Value)
                            dto.ActividadEconomica = Convert.ToString(val, CultureInfo.InvariantCulture).Trim();
                    }
                }
                catch { }
            }

            EvaluarObligatoriedadRLRTI(dto);
            if (matriz != null && matriz.DocumentosPorAnio.Count > 0)
            {
                bool decl102Obligado = matriz.DocumentosPorAnio.Values.Any(d =>
                    !string.IsNullOrWhiteSpace(d.TipoFormulario)
                    && d.TipoFormulario.IndexOf("102A", StringComparison.OrdinalIgnoreCase) < 0
                    && d.TipoFormulario.IndexOf("Obligadas", StringComparison.OrdinalIgnoreCase) >= 0);
                if (decl102Obligado && !dto.ObligadoContabilidad)
                    dto.MotivoSugerenciaRLRTI = "Advertencia: se detectó una declaración Formulario 102 (Obligados), pero la clasificación actual indica No Obligado.";
                else if (dto.SugeridoObligadoRLRTI && !dto.ObligadoContabilidad)
                    dto.MotivoSugerenciaRLRTI = "Advertencia: " + dto.MotivoSugerenciaRLRTI + " (la selección actual indica No Obligado).";
            }
            return dto;
        }

        public static void GuardarClasificacion(ClasificacionContableNaturalDto dto, int usuarioId, string usuarioNombre, string raizAplicacion)
        {
            if (dto == null || dto.OrdenId <= 0)
                throw new InvalidOperationException("Orden no válida para guardar clasificación contable.");

            EvaluarObligatoriedadRLRTI(dto);
            dto.FormularioTipo = dto.ObligadoContabilidad ? "102" : "102A";
            dto.ConfirmadoPorAnalista = true;
            dto.UsuarioConfirmaId = usuarioId;
            dto.UsuarioConfirmaNombre = usuarioNombre;
            dto.FechaConfirmacionUtc = DateTime.UtcNow;

            string ruta = RutaClasificacion(dto.OrdenId, raizAplicacion);
            File.WriteAllText(ruta, JsonConvert.SerializeObject(dto, Formatting.Indented));
        }

        public static int GuardarDocumentoNatural(
            int ordenId,
            int ventaId,
            int anioFiscal,
            string codigoTipo,
            string nombreArchivo,
            byte[] bytes,
            string estadoRevision,
            string justificacionNoAplica,
            string observacionesAnalista,
            decimal? montoSustentado,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion,
            string ambitoEsperado = null)
        {
            var def = CatalogoDocumentos.FirstOrDefault(d => string.Equals(d.Codigo, codigoTipo, StringComparison.OrdinalIgnoreCase));
            if (def == null)
                throw new InvalidOperationException("El tipo documental '" + codigoTipo + "' no pertenece al catálogo de Personas Naturales.");
            if (!string.IsNullOrWhiteSpace(ambitoEsperado) && !string.Equals(def.Ambito, ambitoEsperado, StringComparison.Ordinal))
                throw new InvalidOperationException("El tipo documental '" + def.Nombre + "' no corresponde a esta sección.");

            // Delega la persistencia física y en GTRentaEmpresaDocContable sin duplicar lógica ni alterar Empresas
            if (!string.IsNullOrWhiteSpace(nombreArchivo) && bytes != null && bytes.Length > 0)
            {
                return GuardarDocumentoEnTabla(ordenId, ventaId, anioFiscal, def, nombreArchivo, bytes,
                    estadoRevision, justificacionNoAplica, observacionesAnalista, montoSustentado, usuarioId, usuarioNombre, raizAplicacion);
            }

            return GuardarDocumentoEnTabla(ordenId, ventaId, anioFiscal, def, null, null,
                estadoRevision, justificacionNoAplica, observacionesAnalista, montoSustentado, usuarioId, usuarioNombre, raizAplicacion);
        }

        private static int GuardarDocumentoEnTabla(
            int ordenId,
            int ventaId,
            int anioFiscal,
            TipoDocNaturalRentaDef def,
            string nombreArchivo,
            byte[] bytes,
            string estadoRevision,
            string justificacionNoAplica,
            string observacionesAnalista,
            decimal? montoSustentado,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            if (ordenId <= 0 || ventaId <= 0)
                throw new InvalidOperationException("Orden y venta son obligatorios.");
            string estadoNorm = (estadoRevision ?? RentaEmpresasFlujoService.EstadoCargado).Trim().ToUpperInvariant();
            if (!RentaEmpresasFlujoService.EstadosPermitidos.Contains(estadoNorm))
                throw new InvalidOperationException("Estado de revisión no válido.");

            int anioFinal = def.PorEjercicio ? anioFiscal : 0;
            if (def.PorEjercicio && anioFinal <= 0)
                throw new InvalidOperationException("Seleccione el ejercicio fiscal para el documento '" + def.Nombre + "'.");
            if (estadoNorm == RentaEmpresasFlujoService.EstadoNoAplica && string.IsNullOrWhiteSpace(justificacionNoAplica))
                throw new InvalidOperationException("Debe registrar una justificación cuando el documento se marca como NO APLICA.");

            bool tieneArchivo = bytes != null && bytes.Length > 0;
            bool esSoloCambioEstado = !tieneArchivo
                && (estadoNorm == RentaEmpresasFlujoService.EstadoValidado || estadoNorm == RentaEmpresasFlujoService.EstadoObservado);

            if (!tieneArchivo && !esSoloCambioEstado && estadoNorm != RentaEmpresasFlujoService.EstadoNoAplica && estadoNorm != RentaEmpresasFlujoService.EstadoPendiente)
                throw new InvalidOperationException("Adjunte un archivo o marque el documento como NO APLICA.");

            string nombreLimpio = null, rutaRel = null, hashSha = null;
            long? tamano = null;

            if (tieneArchivo)
            {
                if (bytes.Length > 15 * 1024 * 1024)
                    throw new InvalidOperationException("El archivo supera el tamaño máximo permitido de 15 MB.");
                nombreLimpio = Path.GetFileName(nombreArchivo ?? "documento.pdf");
                string ext = (Path.GetExtension(nombreLimpio) ?? string.Empty).ToLowerInvariant();
                if (ext != ".pdf" && ext != ".xlsx" && ext != ".xlsm" && ext != ".xls" && ext != ".docx" && ext != ".png" && ext != ".jpg" && ext != ".jpeg")
                    throw new InvalidOperationException("Formato no permitido (" + ext + "). Use PDF, Excel, Word o imagen.");

                using (var sha = System.Security.Cryptography.SHA256.Create())
                    hashSha = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

                string shortHash = hashSha.Substring(0, 12);
                string relDir = string.Format(CultureInfo.InvariantCulture, "Documentos/OrdenesDevoluciones/{0}/CONTABILIDAD_RENTA", ordenId);
                string fisDir = Path.Combine(raizAplicacion, relDir.Replace('/', Path.DirectorySeparatorChar));
                if (!Directory.Exists(fisDir)) Directory.CreateDirectory(fisDir);

                string fileDisk = string.Format(CultureInfo.InvariantCulture, "{0}_{1}_{2}{3}", def.Codigo, anioFinal, shortHash, ext);
                string fisPath = Path.Combine(fisDir, fileDisk);
                File.WriteAllBytes(fisPath, bytes);
                rutaRel = "~/" + relDir + "/" + fileDisk;
                tamano = bytes.LongLength;
            }

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!RentaEmpresasFlujoService.TablasExisten())
                    throw new InvalidOperationException("Falta ejecutar el script db/20261202_001_renta_empresas_flujo_contable.sql en SQL Server.");

                using (var tx = cn.BeginTransaction())
                {
                    if (esSoloCambioEstado)
                    {
                        var existentes = new List<Tuple<int, string, string>>();
                        using (var cmdExist = new SqlCommand(@"
                            SELECT Id, ISNULL(RutaArchivo, ''), ISNULL(NombreArchivo, '')
                            FROM dbo.GTRentaEmpresaDocContable WITH (UPDLOCK, HOLDLOCK)
                            WHERE OrdenId = @oi AND AnioFiscal = @anio AND CodigoTipo = @cod AND EsActivo = 1", cn, tx))
                        {
                            cmdExist.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                            cmdExist.Parameters.Add("@anio", SqlDbType.Int).Value = anioFinal;
                            cmdExist.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                            using (var rd = cmdExist.ExecuteReader())
                            {
                                while (rd.Read())
                                    existentes.Add(Tuple.Create(rd.GetInt32(0), rd.GetString(1).Trim(), rd.GetString(2).Trim()));
                            }
                        }

                        if (existentes.Count == 0)
                            throw new InvalidOperationException("Adjunte un archivo o marque el documento como NO APLICA.");
                        if (existentes.Count > 1)
                            throw new InvalidOperationException("Existen múltiples registros activos para el documento '" + def.Nombre + "'. No se puede actualizar automáticamente.");

                        var docExist = existentes[0];
                        if (string.IsNullOrWhiteSpace(docExist.Item2))
                            throw new InvalidOperationException("El documento '" + def.Nombre + "' no tiene un archivo asociado para validar.");

                        string rutaFisica = Cliente360DocumentosService.ResolverRuta(docExist.Item2, raizAplicacion);
                        if (string.IsNullOrWhiteSpace(rutaFisica) || !File.Exists(rutaFisica))
                            throw new InvalidOperationException("No se encontró el archivo físico del documento '" + (string.IsNullOrWhiteSpace(docExist.Item3) ? def.Nombre : docExist.Item3) + "' en el servidor.");

                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.GTRentaEmpresaDocContable
                            SET EstadoRevision = @est,
                                ObservacionesAnalista = CASE WHEN @obs IS NOT NULL THEN @obs ELSE ObservacionesAnalista END,
                                MontoSustentado = COALESCE(@monto, MontoSustentado),
                                UsuarioRevisa = @ur,
                                UsuarioRevisaNombre = @urn,
                                FechaRevision = SYSUTCDATETIME()
                            WHERE Id = @id AND OrdenId = @oi AND EsActivo = 1", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@est", SqlDbType.VarChar, 20).Value = estadoNorm;
                            cmdUpd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = string.IsNullOrWhiteSpace(observacionesAnalista) ? (object)DBNull.Value : observacionesAnalista.Trim();
                            var pMonto = cmdUpd.Parameters.Add("@monto", SqlDbType.Decimal);
                            pMonto.Precision = 18; pMonto.Scale = 2;
                            pMonto.Value = montoSustentado.HasValue ? (object)montoSustentado.Value : DBNull.Value;
                            cmdUpd.Parameters.Add("@ur", SqlDbType.Int).Value = usuarioId;
                            cmdUpd.Parameters.Add("@urn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = docExist.Item1;
                            cmdUpd.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                            cmdUpd.ExecuteNonQuery();
                        }

                        tx.Commit();
                        return docExist.Item1;
                    }

                    int version = 1;
                    using (var cmdPrev = new SqlCommand(@"
                        SELECT ISNULL(MAX(Version), 0)
                        FROM dbo.GTRentaEmpresaDocContable WITH (UPDLOCK, HOLDLOCK)
                        WHERE OrdenId = @oi AND AnioFiscal = @anio AND CodigoTipo = @cod", cn, tx))
                    {
                        cmdPrev.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        cmdPrev.Parameters.Add("@anio", SqlDbType.Int).Value = anioFinal;
                        cmdPrev.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                        version = Convert.ToInt32(cmdPrev.ExecuteScalar(), CultureInfo.InvariantCulture) + 1;
                    }

                    using (var cmdDes = new SqlCommand(@"
                        UPDATE dbo.GTRentaEmpresaDocContable SET EsActivo = 0
                        WHERE OrdenId = @oi AND AnioFiscal = @anio AND CodigoTipo = @cod AND EsActivo = 1", cn, tx))
                    {
                        cmdDes.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        cmdDes.Parameters.Add("@anio", SqlDbType.Int).Value = anioFinal;
                        cmdDes.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                        cmdDes.ExecuteNonQuery();
                    }

                    int nuevoId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTRentaEmpresaDocContable
                        (OrdenId, VentaId, AnioFiscal, Categoria, CodigoTipo, NombreTipo,
                         NombreArchivo, RutaArchivo, HashSha256, TamanoBytes, EstadoRevision,
                         JustificacionNoAplica, ObservacionesAnalista, MontoSustentado, EsActivo, Version,
                         UsuarioCarga, UsuarioCargaNombre, UsuarioRevisa, UsuarioRevisaNombre, FechaRevision)
                        VALUES
                        (@oi, @vi, @anio, @cat, @cod, @nom,
                         @na, @ra, @hash, @tam, @est,
                         @just, @obs, @monto, 1, @ver,
                         @uc, @ucn, @ur, @urn, CASE WHEN @est IN ('VALIDADO','OBSERVADO','NO_APLICA') THEN SYSUTCDATETIME() ELSE NULL END);
                        SELECT CAST(SCOPE_IDENTITY() AS INT);", cn, tx))
                    {
                        cmdIns.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        cmdIns.Parameters.Add("@vi", SqlDbType.Int).Value = ventaId;
                        cmdIns.Parameters.Add("@anio", SqlDbType.Int).Value = anioFinal;
                        cmdIns.Parameters.Add("@cat", SqlDbType.NVarChar, 30).Value = def.Categoria;
                        cmdIns.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                        cmdIns.Parameters.Add("@nom", SqlDbType.NVarChar, 140).Value = def.Nombre;
                        cmdIns.Parameters.Add("@na", SqlDbType.NVarChar, 260).Value = (object)nombreLimpio ?? DBNull.Value;
                        cmdIns.Parameters.Add("@ra", SqlDbType.NVarChar, 500).Value = (object)rutaRel ?? DBNull.Value;
                        cmdIns.Parameters.Add("@hash", SqlDbType.Char, 64).Value = (object)hashSha ?? DBNull.Value;
                        cmdIns.Parameters.Add("@tam", SqlDbType.BigInt).Value = (object)tamano ?? DBNull.Value;
                        cmdIns.Parameters.Add("@est", SqlDbType.VarChar, 20).Value = estadoNorm;
                        cmdIns.Parameters.Add("@just", SqlDbType.NVarChar, 500).Value = string.IsNullOrWhiteSpace(justificacionNoAplica) ? (object)DBNull.Value : justificacionNoAplica.Trim();
                        cmdIns.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = string.IsNullOrWhiteSpace(observacionesAnalista) ? (object)DBNull.Value : observacionesAnalista.Trim();
                        var pMonto = cmdIns.Parameters.Add("@monto", SqlDbType.Decimal);
                        pMonto.Precision = 18; pMonto.Scale = 2;
                        pMonto.Value = montoSustentado.HasValue ? (object)montoSustentado.Value : DBNull.Value;
                        cmdIns.Parameters.Add("@ver", SqlDbType.Int).Value = version;
                        cmdIns.Parameters.Add("@uc", SqlDbType.Int).Value = usuarioId;
                        cmdIns.Parameters.Add("@ucn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                        cmdIns.Parameters.Add("@ur", SqlDbType.Int).Value = estadoNorm == RentaEmpresasFlujoService.EstadoCargado ? (object)DBNull.Value : usuarioId;
                        cmdIns.Parameters.Add("@urn", SqlDbType.NVarChar, 150).Value = estadoNorm == RentaEmpresasFlujoService.EstadoCargado ? (object)DBNull.Value : ((object)usuarioNombre ?? DBNull.Value);

                        nuevoId = Convert.ToInt32(cmdIns.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    tx.Commit();
                    return nuevoId;
                }
            }
        }

        public static List<ValidacionNaturalPeriodoDto> CalcularValidacionesYResumen(
            MatrizAnalisisRentaDto matriz,
            List<DocContableRentaDto> docs,
            ClasificacionContableNaturalDto clasificacion,
            int? ordenId = null,
            string raizAplicacion = null)
        {
            var resultado = new List<ValidacionNaturalPeriodoDto>();
            if (matriz == null) return resultado;

            bool obligado = clasificacion != null && clasificacion.ObligadoContabilidad;
            string motivo = clasificacion != null ? clasificacion.MotivoReclamo : MotivoPagoExceso;

            decimal ValorCas(string cas, int anio)
            {
                var fila = matriz.Filas.FirstOrDefault(f => f.Casillero == cas);
                if (fila == null || !fila.PorAnio.TryGetValue(anio, out var c) || c == null) return 0m;
                return c.ValorAjustado ?? c.ValorDeclarado ?? 0m;
            }

            for (int idx = 0; idx < matriz.Periodos.Count; idx++)
            {
                int anio = matriz.Periodos[idx];
                matriz.ResumenPorAnio.TryGetValue(anio, out var resAnio);
                var docsAnio = (docs ?? new List<DocContableRentaDto>()).Where(d => d.AnioFiscal == anio).ToList();

                decimal MontoDocValidado(string cod)
                {
                    var d = docsAnio.FirstOrDefault(x => x.CodigoTipo == cod && x.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado);
                    return d != null && d.MontoSustentado.HasValue ? d.MontoSustentado.Value : 0m;
                }
                decimal MontoDocCargado(string cod)
                {
                    var d = docsAnio.FirstOrDefault(x => x.CodigoTipo == cod);
                    return d != null && d.MontoSustentado.HasValue ? d.MontoSustentado.Value : 0m;
                }

                decimal impBruto = ValorCas("839", anio) + ValorCas("857", anio) + ValorCas("063", anio);
                decimal rebajaGp = ValorCas("828", anio);
                decimal exoneraciones = ValorCas("852", anio);
                decimal impNeto = Math.Max(0m, impBruto - rebajaGp - exoneraciones);

                decimal retGen = ValorCas("845", anio);
                decimal retDep = ValorCas("846", anio);
                decimal otrosRet = ValorCas("847", anio) + ValorCas("848", anio) + ValorCas("849", anio) + ValorCas("858", anio);
                decimal retDecl = retGen + retDep + otrosRet;

                decimal credAntDecl = ValorCas("850", anio);
                decimal credIsdDecl = ValorCas("851", anio);
                decimal anticipos = ValorCas("840", anio) + ValorCas("843", anio);
                decimal saldoDecl = resAnio != null ? resAnio.SaldoFavorDeclarado : 0m;

                decimal retComp = MontoDocCargado("COMPROBANTES_RETENCION");
                decimal retRdep = MontoDocCargado("CERTIFICADO_RDEP");
                decimal retMayor = MontoDocCargado("MAYOR_RETENCIONES_IR");

                decimal retCompVal = MontoDocValidado("COMPROBANTES_RETENCION");
                decimal retRdepVal = MontoDocValidado("CERTIFICADO_RDEP");
                decimal retMayorVal = MontoDocValidado("MAYOR_RETENCIONES_IR");

                decimal retSust;
                if (obligado)
                {
                    decimal compTotalVal = retCompVal + retRdepVal;
                    retSust = retMayorVal > 0m && compTotalVal > 0m
                        ? Math.Min(retMayorVal, compTotalVal)
                        : Math.Max(retMayorVal, compTotalVal);
                }
                else
                {
                    // No obligados: retenciones sustentadas provienen de comprobantes SRI y/o F107 RDEP
                    retSust = retCompVal + retRdepVal;
                }

                decimal credAntSust = obligado ? MontoDocValidado("MAYOR_CREDITO_ANT") : credAntDecl;
                decimal totalCreditosSust = retSust + credAntSust + credIsdDecl + anticipos;
                decimal saldoCalc = resAnio != null ? resAnio.SaldoFavorCalculado : Math.Max(0m, (retDecl + credAntDecl + credIsdDecl + anticipos) - impNeto);
                decimal saldoVerificado = Math.Max(0m, totalCreditosSust - impNeto);

                decimal valorPotencial = saldoVerificado > 0m ? saldoVerificado : saldoCalc;
                string tipoResultado = valorPotencial > 0m
                    ? (motivo == MotivoPagoIndebido ? "PAGO_INDEBIDO" : "PAGO_EXCESO")
                    : "SIN_SALDO_RECLAMABLE";

                var item = new ValidacionNaturalPeriodoDto
                {
                    AnioFiscal = anio,
                    ImpuestoCausadoBruto = impBruto,
                    RebajaGastosPersonales = rebajaGp,
                    ExoneracionesLeyes = exoneraciones,
                    ImpuestoCausadoNeto = impNeto,
                    RetencionesGenerales = retGen,
                    RetencionesDependencia = retDep,
                    OtrosCreditosRetencion = otrosRet,
                    RetencionesDeclaradas = retDecl,
                    RetencionesComprobantes = retComp,
                    RetencionesRdep = retRdep,
                    RetencionesMayor = retMayor,
                    RetencionesSustentadas = retSust,
                    CreditoAniosAntDeclarado = credAntDecl,
                    CreditoAniosAntSustentado = credAntSust,
                    CreditoIsdDeclarado = credIsdDecl,
                    AnticiposPagados = anticipos,
                    TotalCreditosSustentados = totalCreditosSust,
                    SaldoFavorDeclarado = saldoDecl,
                    SaldoFavorCalculado = saldoCalc,
                    SaldoFavorVerificado = saldoVerificado,
                    ValorPotencialReclamable = valorPotencial,
                    TipoSaldoResultado = tipoResultado
                };

                if (!matriz.DocumentosPorAnio.ContainsKey(anio))
                    item.Alertas.Add("Falta cargar la declaración F102/102A del ejercicio " + anio + ".");
                if (retGen > 0m && retComp == 0m)
                    item.Alertas.Add("Casillero 845 ($ " + retGen.ToString("N2", CultureInfo.InvariantCulture) + ") pendiente de respaldo de comprobantes de retención.");

                ConciliacionDependenciaEjercicioDto concDep = null;
                if (ordenId.HasValue && ordenId.Value > 0)
                {
                    concDep = RentaFormulario107Service.ObtenerConciliacionEjercicio(
                        AnalisisDocumentalRentaService.OrigenOrden, ordenId.Value, anio, retDep, raizAplicacion);
                }

                bool tieneCertRdepLegacy = docsAnio.Any(d => d.CodigoTipo == "CERTIFICADO_RDEP"
                    && (d.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado || d.EstadoRevision == RentaEmpresasFlujoService.EstadoCargado));
                if ((retDep > 0m || (concDep != null && concDep.TieneRelacionDependencia))
                    && (concDep == null || concDep.CantidadFormularios107 == 0)
                    && !tieneCertRdepLegacy)
                {
                    item.Alertas.Add("Existen retenciones o marca de relación de dependencia (casillero 846); cargue el Formulario 107 correspondiente.");
                }
                if (concDep != null && concDep.Alertas != null && concDep.Alertas.Count > 0)
                {
                    foreach (var alDep in concDep.Alertas)
                    {
                        if (!item.Alertas.Contains(alDep))
                            item.Alertas.Add(alDep);
                    }
                }
                if (rebajaGp > 0m && !docsAnio.Any(d => d.CodigoTipo == "ANEXO_GASTOS_PERSONALES"))
                    item.Alertas.Add("Aplica rebaja por gastos personales (casillero 828); se recomienda adjuntar el Anexo de Gastos Personales.");
                if (retDecl > 0m && retSust > 0m && Math.Abs(retDecl - retSust) > 0.01m)
                    item.Alertas.Add("Diferencia entre retenciones declaradas ($ " + retDecl.ToString("N2", CultureInfo.InvariantCulture) + ") y sustentadas ($ " + retSust.ToString("N2", CultureInfo.InvariantCulture) + ").");
                if (obligado && retDecl > 0m && retMayorVal == 0m)
                    item.Alertas.Add("Contribuyente obligado a llevar contabilidad: falta validar el Libro Mayor de retenciones en la fuente.");
                if (idx > 0)
                {
                    int anioAnt = matriz.Periodos[idx - 1];
                    if (matriz.ResumenPorAnio.TryGetValue(anioAnt, out var resPrev)
                        && resPrev.SaldoFavorDeclarado > 0m
                        && Math.Abs(credAntDecl - resPrev.SaldoFavorDeclarado) > 0.01m)
                    {
                        item.Alertas.Add("Arrastre de crédito tributario (casillero 850: $ " + credAntDecl.ToString("N2", CultureInfo.InvariantCulture)
                            + ") difiere del saldo a favor del ejercicio " + anioAnt + " ($ " + resPrev.SaldoFavorDeclarado.ToString("N2", CultureInfo.InvariantCulture) + ").");
                    }
                }
                if (valorPotencial <= 0m && matriz.DocumentosPorAnio.ContainsKey(anio))
                    item.Alertas.Add("El ejercicio " + anio + " no presenta saldo a favor reclamable (impuesto causado cubierto sin excedente).");

                resultado.Add(item);
            }
            return resultado;
        }

        public static void CerrarYFinalizarAnalisis(
            ContextoOrdenRentaFlujoDto ctx,
            ClasificacionContableNaturalDto clasificacion,
            decimal valorRecuperableFinal,
            string observacionCierre,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            if (ctx == null || ctx.OrdenId <= 0 || ctx.VentaId <= 0)
                throw new InvalidOperationException("Contexto de orden no válido.");
            if (valorRecuperableFinal <= 0m)
                throw new InvalidOperationException("No existe saldo a favor reclamable mayor a cero. No se puede finalizar como reclamo con devolución.");

            bool obligado = clasificacion != null && clasificacion.ObligadoContabilidad;
            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
            foreach (int anio in ctx.Periodos)
            {
                if (!matriz.DocumentosPorAnio.ContainsKey(anio))
                    throw new InvalidOperationException("Falta cargar la declaración F102/102A del ejercicio " + anio + " antes de cerrar.");
            }

            var docs = RentaEmpresasFlujoService.ListarDocumentosContables(ctx.OrdenId);
            foreach (var def in CatalogoDocumentos.Where(d => d.AplicaACondicion(obligado) && d.EsObligatorio(obligado)))
            {
                if (def.PorEjercicio)
                {
                    foreach (int anio in ctx.Periodos)
                    {
                        var doc = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == anio);
                        if (doc == null || (doc.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado && doc.EstadoRevision != RentaEmpresasFlujoService.EstadoNoAplica))
                            throw new InvalidOperationException("Documento obligatorio pendiente de validación: " + def.Nombre + " (" + anio + ").");
                    }
                }
                else
                {
                    var doc = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo);
                    if (doc == null || (doc.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado && doc.EstadoRevision != RentaEmpresasFlujoService.EstadoNoAplica))
                        throw new InvalidOperationException("Documento obligatorio pendiente de validación: " + def.Nombre + ".");
                }
            }

            var depStore = RentaFormulario107Service.CargarStore(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, raizAplicacion);
            foreach (int anio in ctx.Periodos)
            {
                decimal ret846 = 0m;
                var fila846 = matriz.Filas.FirstOrDefault(f => f.Casillero == "846");
                if (fila846 != null && fila846.PorAnio.TryGetValue(anio, out var celda846) && celda846 != null)
                    ret846 = celda846.ValorAjustado ?? celda846.ValorDeclarado ?? 0m;

                var conc = RentaFormulario107Service.ObtenerConciliacionEjercicio(
                    AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, anio, ret846, raizAplicacion);

                if (conc.TieneRelacionDependencia || ret846 > 0m)
                {
                    bool tieneRdepLegacyValidado = docs.Any(x => x.CodigoTipo == "CERTIFICADO_RDEP" && x.AnioFiscal == anio && x.EstadoRevision == RentaEmpresasFlujoService.EstadoValidado);
                    var f107Anio = depStore.Documentos.Where(x => x.EsActivo && x.AnioFiscal == anio && x.TipoRespaldo == RentaFormulario107Service.TipoFormulario107).ToList();
                    if (f107Anio.Count == 0 && !tieneRdepLegacyValidado)
                        throw new InvalidOperationException("El ejercicio " + anio + " registra relación de dependencia (casillero 846); cargue y valide al menos un Formulario 107 antes de cerrar.");

                    if (f107Anio.Any(x => x.EstadoRevision != RentaEmpresasFlujoService.EstadoValidado))
                        throw new InvalidOperationException("Existen Formularios 107 pendientes de validación o con observaciones en el ejercicio " + anio + ".");
                }

                if (depStore.Documentos.Any(x => x.EsActivo && x.AnioFiscal == anio && x.TipoRespaldo == RentaFormulario107Service.TipoRdepComplementario && x.EstadoRevision == RentaEmpresasFlujoService.EstadoObservado))
                    throw new InvalidOperationException("Existe un RDEP complementario observado en el ejercicio " + anio + "; subsánelo o reemplácelo antes de cerrar.");
            }

            var infWord = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId);
            bool tieneEscrito = docs.Any(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA" || d.CodigoTipo == "ESCRITO_INICIAL_FIRMADO");
            if ((infWord == null || infWord.Contenido == null || infWord.Contenido.Length == 0) && !tieneEscrito)
                throw new InvalidOperationException("Debe generar la Solicitud / Escrito Inicial o el Informe de Diagnóstico antes de cerrar.");

            var validaciones = CalcularValidacionesYResumen(matriz, docs, clasificacion, ctx.OrdenId, raizAplicacion);
            int difPendientes = validaciones.Sum(v => v.Alertas.Count);

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!RentaEmpresasFlujoService.TablasExisten())
                    throw new InvalidOperationException("Falta ejecutar el script db/20261202_001_renta_empresas_flujo_contable.sql en SQL Server.");

                using (var cmdUpd = new SqlCommand(@"
                    IF EXISTS (SELECT 1 FROM dbo.GTRentaEmpresaCierreFlujo WHERE OrdenId = @oi)
                        UPDATE dbo.GTRentaEmpresaCierreFlujo
                        SET ValorRecuperableSustentado = @val, DiferenciasPendientes = @dif,
                            ObservacionCierre = @obs, EsCerrado = 1, UsuarioCierre = @uc,
                            UsuarioCierreNombre = @ucn, FechaCierre = SYSUTCDATETIME()
                        WHERE OrdenId = @oi;
                    ELSE
                        INSERT INTO dbo.GTRentaEmpresaCierreFlujo
                        (OrdenId, VentaId, ValorRecuperableSustentado, DiferenciasPendientes, ObservacionCierre, EsCerrado, UsuarioCierre, UsuarioCierreNombre, FechaCierre)
                        VALUES (@oi, @vi, @val, @dif, @obs, 1, @uc, @ucn, SYSUTCDATETIME());

                    UPDATE dbo.GTORDENESDEVOLUCIONES
                    SET ValorRecuperable = @val, FechaActualizacion = GETDATE(), ActualizadoPor = @uc
                    WHERE Id = @oi;", cn))
                {
                    cmdUpd.Parameters.Add("@oi", SqlDbType.Int).Value = ctx.OrdenId;
                    cmdUpd.Parameters.Add("@vi", SqlDbType.Int).Value = ctx.VentaId;
                    var pVal = cmdUpd.Parameters.Add("@val", SqlDbType.Decimal);
                    pVal.Precision = 18; pVal.Scale = 2; pVal.Value = valorRecuperableFinal;
                    cmdUpd.Parameters.Add("@dif", SqlDbType.Int).Value = difPendientes;
                    cmdUpd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = string.IsNullOrWhiteSpace(observacionCierre) ? (object)DBNull.Value : observacionCierre.Trim();
                    cmdUpd.Parameters.Add("@uc", SqlDbType.Int).Value = usuarioId;
                    cmdUpd.Parameters.Add("@ucn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                    cmdUpd.ExecuteNonQuery();
                }
            }

            if (infWord != null && infWord.Contenido != null && infWord.Contenido.Length > 0)
            {
                RentaInformeDiagnosticoWordService.MarcarEnviadoComercial(infWord.Id, usuarioId, usuarioNombre);
                RegistrarInformeNaturalEnCliente360(ctx, infWord, usuarioId, raizAplicacion);
            }

            OrdenesDevolucionesGestionService.GestionarAnalisisRenta(ctx.VentaId, usuarioId, true);
        }

        private static void RegistrarInformeNaturalEnCliente360(
            ContextoOrdenRentaFlujoDto ctx,
            InformeDiagnosticoAlmacenadoDto inf,
            int usuarioId,
            string raizAplicacion)
        {
            if (ctx.ClienteId <= 0 || inf == null || inf.Contenido == null || inf.Contenido.Length == 0)
                return;

            string hash = inf.HashSha256;
            if (string.IsNullOrEmpty(hash))
            {
                using (var sha = System.Security.Cryptography.SHA256.Create())
                    hash = BitConverter.ToString(sha.ComputeHash(inf.Contenido)).Replace("-", "");
            }

            string shortHash = hash.Length >= 12 ? hash.Substring(0, 12) : hash;
            string rutaRel = string.Format(CultureInfo.InvariantCulture,
                "~/Documentos/OrdenesDevoluciones/{0}/INFORME_RENTA/InformeDiagnostico_Orden_{0}_v{1}_{2}.docx",
                ctx.OrdenId, inf.Version, shortHash);
            string baseDir = !string.IsNullOrWhiteSpace(raizAplicacion)
                ? raizAplicacion
                : (HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory);
            string fisica = Cliente360DocumentosService.ResolverRuta(rutaRel, baseDir);
            if (!File.Exists(fisica))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fisica));
                File.WriteAllBytes(fisica, inf.Contenido);
            }

            string procLimpio = string.IsNullOrWhiteSpace(ctx.Proceso) ? ("Orden_" + ctx.OrdenId) : ctx.Proceso.Trim();
            string nombreVisible = string.Format(CultureInfo.InvariantCulture, "Informe_Diagnostico_Renta_{0}_v{1}.docx", procLimpio, inf.Version);
            string analista = string.IsNullOrWhiteSpace(inf.UsuarioModificaNombre) ? inf.UsuarioGeneraNombre : inf.UsuarioModificaNombre;
            string comentario = string.Format(CultureInfo.InvariantCulture,
                "Servicio: Reclamo de Renta Naturales (69). Venta #{0}. Orden #{1}. Proceso: {2}. Ejercicios: {3}. Versión: v{4}. Analista: {5}. SHA256: {6}",
                ctx.VentaId, ctx.OrdenId, procLimpio,
                ctx.Periodos.Count > 0 ? string.Join(", ", ctx.Periodos) : "N/D",
                inf.Version, string.IsNullOrWhiteSpace(analista) ? "N/D" : analista, hash);

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                    BEGIN
                        IF NOT EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK)
                                       WHERE ClienteId = @cliente AND ArchivoRuta = @ruta)
                        BEGIN
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@cliente, @usuario, GETDATE(), @tipoAtencion, 'FINALIZADO', @comentario, @nombre, @ruta, @tipo, @tamano);
                        END
                    END", cn))
                {
                    cmd.Parameters.Add("@cliente", SqlDbType.Int).Value = ctx.ClienteId;
                    cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = usuarioId > 0 ? usuarioId : 1;
                    cmd.Parameters.Add("@tipoAtencion", SqlDbType.NVarChar, 200).Value = "Informe de Diagnóstico — Reclamo de Renta Naturales";
                    cmd.Parameters.Add("@comentario", SqlDbType.NVarChar, -1).Value = comentario;
                    cmd.Parameters.Add("@nombre", SqlDbType.NVarChar, 255).Value = nombreVisible;
                    cmd.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaRel;
                    cmd.Parameters.Add("@tipo", SqlDbType.NVarChar, 150).Value = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
                    cmd.Parameters.Add("@tamano", SqlDbType.BigInt).Value = (long)inf.Contenido.Length;
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
