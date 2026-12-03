using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Hosting;
using OfficeOpenXml;

namespace AspxMvc.GestionTributaria
{
    public sealed class TipoDocContableRentaDef
    {
        public string Codigo { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; } // PRINCIPAL | COMPLEMENTARIA
        public string Ambito { get; set; } // LEGAL_ADMIN | CONTABLE_TRIBUTARIO
        public bool PorEjercicio { get; set; }
        public bool ObligatorioPorDefecto { get; set; }
    }

    public sealed class DocContableRentaDto
    {
        public int Id { get; set; }
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int AnioFiscal { get; set; }
        public string Categoria { get; set; }
        public string CodigoTipo { get; set; }
        public string NombreTipo { get; set; }
        public string NombreArchivo { get; set; }
        public string RutaArchivo { get; set; }
        public string HashSha256 { get; set; }
        public long? TamanoBytes { get; set; }
        public string EstadoRevision { get; set; }
        public string JustificacionNoAplica { get; set; }
        public string ObservacionesAnalista { get; set; }
        public decimal? MontoSustentado { get; set; }
        public int Version { get; set; }
        public string UsuarioCargaNombre { get; set; }
        public DateTime FechaCarga { get; set; }
        public string UsuarioRevisaNombre { get; set; }
        public DateTime? FechaRevision { get; set; }
    }

    public sealed class RegistroContableRentaDto
    {
        public int Id { get; set; }
        public int DocumentoContableId { get; set; }
        public int AnioFiscal { get; set; }
        public string CodigoTipo { get; set; }
        public string CuentaCodigo { get; set; }
        public string CuentaNombre { get; set; }
        public DateTime? FechaMovimiento { get; set; }
        public string NumeroComprobante { get; set; }
        public string IdentificacionEmisor { get; set; }
        public string Descripcion { get; set; }
        public decimal Debito { get; set; }
        public decimal Credito { get; set; }
        public decimal Saldo { get; set; }
        public bool Validado { get; set; }
        public string Observacion { get; set; }
    }

    public sealed class ValidacionContablePeriodoDto
    {
        public int AnioFiscal { get; set; }
        public decimal ImpuestoCausado { get; set; }
        public decimal RetencionesDeclaradas { get; set; }
        public decimal RetencionesMayor { get; set; }
        public decimal RetencionesComprobantes { get; set; }
        public decimal RetencionesSustentadas { get; set; }
        public decimal CreditoAniosAntDeclarado { get; set; }
        public decimal CreditoAniosAntMayor { get; set; }
        public decimal CreditoAniosAntSustentado { get; set; }
        public decimal CreditoIsdDeclarado { get; set; }
        public decimal CreditoIsdSustentado { get; set; }
        public decimal CompensacionesSustentadas { get; set; }
        public decimal TotalCreditosSustentados { get; set; }
        public decimal SaldoFavorDeclarado { get; set; }
        public decimal SaldoFavorVerificado { get; set; }
        public decimal ValorRecuperableRecomendado { get; set; }
        public decimal DiferenciaRetenciones { get { return RetencionesDeclaradas - RetencionesSustentadas; } }
        public decimal DiferenciaCreditoAnt { get { return CreditoAniosAntDeclarado - CreditoAniosAntSustentado; } }
        public decimal DiferenciaSaldoFavor { get { return SaldoFavorDeclarado - SaldoFavorVerificado; } }
        public List<string> Alertas { get; private set; }

        public ValidacionContablePeriodoDto()
        {
            Alertas = new List<string>();
        }
    }

    public sealed class CierreRentaEmpresasDto
    {
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public decimal ValorRecuperableSustentado { get; set; }
        public int DiferenciasPendientes { get; set; }
        public string ObservacionCierre { get; set; }
        public bool EsCerrado { get; set; }
        public string UsuarioCierreNombre { get; set; }
        public DateTime? FechaCierre { get; set; }
    }

    public sealed class ContextoOrdenRentaFlujoDto
    {
        public int OrdenId { get; set; }
        public int VentaId { get; set; }
        public int ClienteId { get; set; }
        public int ServicioId { get; set; }
        public string Ruc { get; set; }
        public string RazonSocial { get; set; }
        public string Proceso { get; set; }
        public string EstadoOrden { get; set; }
        public string Etapa { get; set; }
        public string AnalistaNombre { get; set; }
        public List<int> Periodos { get; private set; }

        public ContextoOrdenRentaFlujoDto()
        {
            Periodos = new List<int>();
        }
    }

    /// <summary>
    /// Servicio especializado para el análisis documental, contable, conciliación y cierre
    /// de Reclamo de Renta Empresas (servicio 68) dentro de Análisis -> Flujo.
    /// </summary>
    public static class RentaEmpresasFlujoService
    {
        public const string EstadoPendiente = "PENDIENTE";
        public const string EstadoCargado = "CARGADO";
        public const string EstadoEnRevision = "EN_REVISION";
        public const string EstadoValidado = "VALIDADO";
        public const string EstadoObservado = "OBSERVADO";
        public const string EstadoNoAplica = "NO_APLICA";

        public static readonly string[] EstadosPermitidos =
        {
            EstadoPendiente, EstadoCargado, EstadoEnRevision, EstadoValidado, EstadoObservado, EstadoNoAplica
        };

        public const string AmbitoLegalAdmin = "LEGAL_ADMIN";
        public const string AmbitoContableTributario = "CONTABLE_TRIBUTARIO";
        public const string AmbitoExpedienteFinal = "EXPEDIENTE_SRI";

        public static readonly IReadOnlyList<TipoDocContableRentaDef> CatalogoDocumentos = new List<TipoDocContableRentaDef>
        {
            // Documentación Legal y Administrativa (Pestaña 2)
            new TipoDocContableRentaDef { Codigo = "CERTIFICADO_DOC", Nombre = "Carta de certificación de documentación (Word generado)", Categoria = "PRINCIPAL", Ambito = AmbitoLegalAdmin, PorEjercicio = false, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "CERTIFICADO_DOC_FIRMADO", Nombre = "Certificado de documentación firmado por el cliente (PDF)", Categoria = "PRINCIPAL", Ambito = AmbitoLegalAdmin, PorEjercicio = false, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "CERT_BANCARIA", Nombre = "Certificación bancaria", Categoria = "COMPLEMENTARIA", Ambito = AmbitoLegalAdmin, PorEjercicio = false, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "NOMBRAMIENTO_REP_LEGAL", Nombre = "Nombramiento del representante legal", Categoria = "COMPLEMENTARIA", Ambito = AmbitoLegalAdmin, PorEjercicio = false, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "PODER_REPRESENTACION", Nombre = "Poder de representación", Categoria = "COMPLEMENTARIA", Ambito = AmbitoLegalAdmin, PorEjercicio = false, ObligatorioPorDefecto = false },

            // Documentación Contable y Tributaria (Pestaña 3)
            new TipoDocContableRentaDef { Codigo = "MAYOR_RETENCIONES_IR", Nombre = "Libro mayor de retenciones en la fuente de IR", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "MAYOR_CREDITO_ANT", Nombre = "Libro mayor de crédito tributario de años anteriores", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "ESTADO_SITUACION", Nombre = "Estado de situación financiera", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "ESTADO_RESULTADOS", Nombre = "Estado de resultados", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "ASIENTO_COMPENSACION", Nombre = "Asientos de compensación", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "PLAN_CUENTAS", Nombre = "Plan de cuentas de la empresa", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = false, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "COMPROBANTES_RETENCION", Nombre = "Comprobantes de retención (detalle / soportes)", Categoria = "PRINCIPAL", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = true },
            new TipoDocContableRentaDef { Codigo = "MAYOR_ISD", Nombre = "Libro mayor de retenciones de ISD", Categoria = "COMPLEMENTARIA", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "COMPROBANTES_ISD", Nombre = "Comprobantes de retención de ISD", Categoria = "COMPLEMENTARIA", Ambito = AmbitoContableTributario, PorEjercicio = true, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "CARTA_EXPLICATIVA_CREDITO", Nombre = "Carta explicativa del crédito tributario de años anteriores", Categoria = "COMPLEMENTARIA", Ambito = AmbitoContableTributario, PorEjercicio = false, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "SOPORTES_CREDITO_ARRASTRE", Nombre = "Comprobantes de respaldo de créditos tributarios arrastrados", Categoria = "COMPLEMENTARIA", Ambito = AmbitoContableTributario, PorEjercicio = false, ObligatorioPorDefecto = false },

            // Expediente Definitivo SRI (Pestaña 4)
            new TipoDocContableRentaDef { Codigo = "ESCRITO_INICIAL_RENTA", Nombre = "Escrito inicial de reclamo de Impuesto a la Renta (Word)", Categoria = "PRINCIPAL", Ambito = AmbitoExpedienteFinal, PorEjercicio = true, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "ESCRITO_INICIAL_FIRMADO", Nombre = "Escrito inicial de reclamo firmado", Categoria = "PRINCIPAL", Ambito = AmbitoExpedienteFinal, PorEjercicio = true, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "CARTA_CD_SRI", Nombre = "Carta CD de certificación y responsabilidad digital (Word)", Categoria = "PRINCIPAL", Ambito = AmbitoExpedienteFinal, PorEjercicio = false, ObligatorioPorDefecto = false },
            new TipoDocContableRentaDef { Codigo = "LISTADO_MD5_EXCEL", Nombre = "Listado de documentos digitales y códigos MD5 (Excel)", Categoria = "PRINCIPAL", Ambito = AmbitoExpedienteFinal, PorEjercicio = false, ObligatorioPorDefecto = false }
        };

        public static IReadOnlyList<TipoDocContableRentaDef> CatalogoLegalAdministrativo
        {
            get { return CatalogoDocumentos.Where(d => d.Ambito == AmbitoLegalAdmin).ToList(); }
        }

        public static IReadOnlyList<TipoDocContableRentaDef> CatalogoContableTributario
        {
            get { return CatalogoDocumentos.Where(d => d.Ambito == AmbitoContableTributario).ToList(); }
        }

        private static readonly HashSet<string> CodigosConMontoSustentado = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MAYOR_RETENCIONES_IR",
            "MAYOR_CREDITO_ANT",
            "ESTADO_SITUACION",
            "ESTADO_RESULTADOS",
            "ASIENTO_COMPENSACION",
            "COMPROBANTES_RETENCION",
            "MAYOR_ISD",
            "COMPROBANTES_ISD",
            "SOPORTES_CREDITO_ARRASTRE"
        };

        public static bool RequiereMontoSustentado(string codigoTipo)
        {
            return !string.IsNullOrWhiteSpace(codigoTipo) && CodigosConMontoSustentado.Contains(codigoTipo.Trim());
        }

        public static void ExigirAmbitoDocumento(string codigoTipo, string ambitoEsperado)
        {
            var def = CatalogoDocumentos.FirstOrDefault(x => string.Equals(x.Codigo, codigoTipo, StringComparison.OrdinalIgnoreCase));
            if (def == null)
                throw new InvalidOperationException("Tipo de documento no reconocido: " + codigoTipo);
            if (!string.Equals(def.Ambito, ambitoEsperado, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("El documento '" + def.Nombre + "' no corresponde a esta pestaña (" + ambitoEsperado + ").");
        }

        public static bool TablasExisten()
        {
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                return TablasExisten(cn, null);
            }
        }

        private static bool TablasExisten(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand(@"
                SELECT CASE WHEN OBJECT_ID(N'dbo.GTRentaEmpresaDocContable', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.GTRentaEmpresaRegistroContable', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.GTRentaEmpresaCierreFlujo', N'U') IS NOT NULL
                            THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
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
            if (ctx.ServicioId != OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId)
                throw new InvalidOperationException("Esta vista especializada aplica exclusivamente a Reclamo de Renta Empresas (servicio 68).");

            ctx.Periodos.AddRange(ReclamoRentaPeriodosService.ObtenerPeriodosVenta(ventaId));
            return ctx;
        }

        public static List<DocContableRentaDto> ListarDocumentosContables(int ordenId)
        {
            var res = new List<DocContableRentaDto>();
            if (ordenId <= 0) return res;

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null)) return res;

                using (var cmd = new SqlCommand(@"
                    SELECT Id, OrdenId, VentaId, AnioFiscal, Categoria, CodigoTipo, NombreTipo,
                           NombreArchivo, RutaArchivo, HashSha256, TamanoBytes, EstadoRevision,
                           JustificacionNoAplica, ObservacionesAnalista, MontoSustentado, Version,
                           UsuarioCargaNombre, FechaCarga, UsuarioRevisaNombre, FechaRevision
                    FROM dbo.GTRentaEmpresaDocContable WITH (NOLOCK)
                    WHERE OrdenId = @oi AND EsActivo = 1
                    ORDER BY AnioFiscal ASC, Categoria ASC, Id ASC", cn))
                {
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            res.Add(new DocContableRentaDto
                            {
                                Id = rd.GetInt32(0),
                                OrdenId = rd.GetInt32(1),
                                VentaId = rd.GetInt32(2),
                                AnioFiscal = rd.GetInt32(3),
                                Categoria = rd.GetString(4),
                                CodigoTipo = rd.GetString(5),
                                NombreTipo = rd.GetString(6),
                                NombreArchivo = rd.IsDBNull(7) ? string.Empty : rd.GetString(7),
                                RutaArchivo = rd.IsDBNull(8) ? string.Empty : rd.GetString(8),
                                HashSha256 = rd.IsDBNull(9) ? string.Empty : rd.GetString(9),
                                TamanoBytes = rd.IsDBNull(10) ? (long?)null : rd.GetInt64(10),
                                EstadoRevision = rd.GetString(11),
                                JustificacionNoAplica = rd.IsDBNull(12) ? string.Empty : rd.GetString(12),
                                ObservacionesAnalista = rd.IsDBNull(13) ? string.Empty : rd.GetString(13),
                                MontoSustentado = rd.IsDBNull(14) ? (decimal?)null : rd.GetDecimal(14),
                                Version = rd.GetInt32(15),
                                UsuarioCargaNombre = rd.IsDBNull(16) ? string.Empty : rd.GetString(16),
                                FechaCarga = rd.GetDateTime(17),
                                UsuarioRevisaNombre = rd.IsDBNull(18) ? string.Empty : rd.GetString(18),
                                FechaRevision = rd.IsDBNull(19) ? (DateTime?)null : rd.GetDateTime(19)
                            });
                        }
                    }
                }
            }
            return res;
        }

        public static List<RegistroContableRentaDto> ListarRegistrosContables(int ordenId, int? anioFiscal = null)
        {
            var res = new List<RegistroContableRentaDto>();
            if (ordenId <= 0) return res;

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null)) return res;

                using (var cmd = new SqlCommand(@"
                    SELECT r.Id, r.DocumentoContableId, r.AnioFiscal, r.CodigoTipo, r.CuentaCodigo, r.CuentaNombre,
                           r.FechaMovimiento, r.NumeroComprobante, r.IdentificacionEmisor, r.Descripcion,
                           r.Debito, r.Credito, r.Saldo, r.Validado, r.Observacion
                    FROM dbo.GTRentaEmpresaRegistroContable r WITH (NOLOCK)
                    INNER JOIN dbo.GTRentaEmpresaDocContable d WITH (NOLOCK) ON d.Id = r.DocumentoContableId
                    WHERE r.OrdenId = @oi AND d.EsActivo = 1 AND (@anio IS NULL OR r.AnioFiscal = @anio)
                    ORDER BY r.AnioFiscal ASC, r.CodigoTipo ASC, r.Id ASC", cn))
                {
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                    cmd.Parameters.Add("@anio", SqlDbType.Int).Value = (object)anioFiscal ?? DBNull.Value;
                    using (var rd = cmd.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            res.Add(new RegistroContableRentaDto
                            {
                                Id = rd.GetInt32(0),
                                DocumentoContableId = rd.GetInt32(1),
                                AnioFiscal = rd.GetInt32(2),
                                CodigoTipo = rd.GetString(3),
                                CuentaCodigo = rd.IsDBNull(4) ? string.Empty : rd.GetString(4),
                                CuentaNombre = rd.IsDBNull(5) ? string.Empty : rd.GetString(5),
                                FechaMovimiento = rd.IsDBNull(6) ? (DateTime?)null : rd.GetDateTime(6),
                                NumeroComprobante = rd.IsDBNull(7) ? string.Empty : rd.GetString(7),
                                IdentificacionEmisor = rd.IsDBNull(8) ? string.Empty : rd.GetString(8),
                                Descripcion = rd.IsDBNull(9) ? string.Empty : rd.GetString(9),
                                Debito = rd.GetDecimal(10),
                                Credito = rd.GetDecimal(11),
                                Saldo = rd.GetDecimal(12),
                                Validado = rd.GetBoolean(13),
                                Observacion = rd.IsDBNull(14) ? string.Empty : rd.GetString(14)
                            });
                        }
                    }
                }
            }
            return res;
        }

        public static int GuardarDocumentoContable(
            int ordenId,
            int ventaId,
            int anioFiscal,
            string codigoTipo,
            string nombreArchivo,
            byte[] bytes,
            decimal? montoSustentadoManual,
            string observaciones,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion = null)
        {
            if (ordenId <= 0 || ventaId <= 0) throw new InvalidOperationException("Orden o venta no válida.");
            var def = CatalogoDocumentos.FirstOrDefault(x => string.Equals(x.Codigo, codigoTipo, StringComparison.OrdinalIgnoreCase));
            if (def == null) throw new InvalidOperationException("Tipo de documento contable no admitido: " + codigoTipo);

            if (bytes == null || bytes.Length == 0) throw new InvalidOperationException("El archivo está vacío.");
            if (bytes.Length > 15 * 1024 * 1024) throw new InvalidOperationException("El archivo supera el límite de 15 MB.");

            string limpio = Path.GetFileName(nombreArchivo ?? "documento");
            string ext = (Path.GetExtension(limpio) ?? string.Empty).ToLowerInvariant();
            if (!new[] { ".pdf", ".xlsx", ".xlsm", ".xls", ".docx", ".png", ".jpg", ".jpeg" }.Contains(ext))
                throw new InvalidOperationException("Extensión no permitida (" + ext + "). Use PDF, Excel, Word o imagen.");

            string hash;
            using (var sha = SHA256.Create())
                hash = BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");

            string shortHash = hash.Length >= 12 ? hash.Substring(0, 12) : hash;
            string rutaRel = string.Format(CultureInfo.InvariantCulture,
                "~/Documentos/OrdenesDevoluciones/{0}/CONTABILIDAD_RENTA/{1}_{2}_{3}{4}",
                ordenId, def.Codigo, anioFiscal, shortHash, ext);

            string raiz = raizAplicacion ?? HostingEnvironment.MapPath("~/") ?? AppDomain.CurrentDomain.BaseDirectory;
            string fisica = Cliente360DocumentosService.ResolverRuta(rutaRel, raiz);
            if (!File.Exists(fisica))
            {
                Directory.CreateDirectory(Path.GetDirectoryName(fisica));
                using (var fs = new FileStream(fisica, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    fs.Write(bytes, 0, bytes.Length);
            }

            // Análisis inteligente (Nivel A/B) para documentos contables y tributarios
            AnalisisDocInteligenteDto analisis = null;
            List<RegistroContableRentaDto> registros;
            decimal? montoFinal = montoSustentadoManual;
            string estadoInicialDoc = EstadoCargado;
            string obsFinal = (observaciones ?? string.Empty).Trim();

            if (!string.Equals(def.Codigo, "CERTIFICADO_DOC", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(def.Codigo, "CERTIFICADO_DOC_FIRMADO", StringComparison.OrdinalIgnoreCase))
            {
                string rucCli = string.Empty, razonCli = string.Empty;
                using (var cnCli = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
                {
                    cnCli.Open();
                    using (var cmdCli = new SqlCommand(@"
                        SELECT TOP (1) ISNULL(c.numeroIdentificacion,''), ISNULL(c.nombreRazonSocial,'')
                        FROM dbo.GTORDENESDEVOLUCIONES od WITH (NOLOCK)
                        INNER JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = od.VentaId
                        INNER JOIN dbo.CLIENTES c WITH (NOLOCK) ON c.codCliente = v.idCliente
                        WHERE od.Id = @oi", cnCli))
                    {
                        cmdCli.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        using (var rd = cmdCli.ExecuteReader())
                        {
                            if (rd.Read()) { rucCli = rd.GetString(0); razonCli = rd.GetString(1); }
                        }
                    }
                }

                analisis = RentaDocumentosInteligenciaService.AnalizarDocumento(
                    ordenId, ventaId, anioFiscal, def.Codigo, limpio, bytes, rucCli, razonCli, raiz);

                registros = analisis.RegistrosExtraidos ?? new List<RegistroContableRentaDto>();
                if (!montoFinal.HasValue && analisis.MontoPrincipal.HasValue)
                    montoFinal = analisis.MontoPrincipal.Value;

                if (analisis.EstadoLectura == DocumentoLecturaUniversalService.LecturaVacio ||
                    analisis.EstadoLectura == DocumentoLecturaUniversalService.LecturaCorrupto ||
                    analisis.EstadoLectura == DocumentoLecturaUniversalService.LecturaNoLegible ||
                    analisis.EstadoValidacion == RentaDocumentosInteligenciaService.ValOtroContribuyente ||
                    analisis.EstadoValidacion == RentaDocumentosInteligenciaService.ValOtroEjercicio)
                {
                    estadoInicialDoc = EstadoObservado;
                }
                else if (analisis.EstadoLectura == DocumentoLecturaUniversalService.LecturaRevisionHumana ||
                         analisis.EstadoValidacion == RentaDocumentosInteligenciaService.ValDiferencias ||
                         analisis.EstadoValidacion == RentaDocumentosInteligenciaService.ValPendienteRevision)
                {
                    estadoInicialDoc = EstadoEnRevision;
                }

                if (analisis.Alertas.Count > 0)
                {
                    string alertaTxt = string.Join(" ", analisis.Alertas);
                    obsFinal = string.IsNullOrEmpty(obsFinal) ? alertaTxt : obsFinal + " | " + alertaTxt;
                }
            }
            else
            {
                registros = (ext == ".xlsx" || ext == ".xlsm")
                    ? ExtraerRegistrosExcel(bytes, anioFiscal, def.Codigo)
                    : new List<RegistroContableRentaDto>();
            }

            if (!montoFinal.HasValue && registros.Count > 0)
            {
                decimal sumDeb = registros.Sum(r => r.Debito);
                decimal sumCred = registros.Sum(r => r.Credito);
                decimal sumSaldo = registros.Sum(r => r.Saldo);
                montoFinal = sumSaldo != 0m ? Math.Abs(sumSaldo) : (sumDeb >= sumCred ? sumDeb : sumCred);
            }

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null))
                    throw new InvalidOperationException("Falta ejecutar el script db/20261202_001_renta_empresas_flujo_contable.sql en SQL Server.");

                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    int versionPrev = 0;
                    int idPrev = 0;
                    using (var cmdPrev = new SqlCommand(@"
                        SELECT TOP (1) Id, Version FROM dbo.GTRentaEmpresaDocContable WITH (UPDLOCK, HOLDLOCK)
                        WHERE OrdenId = @oi AND AnioFiscal = @anio AND CodigoTipo = @cod AND EsActivo = 1", cn, tx))
                    {
                        cmdPrev.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        cmdPrev.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                        cmdPrev.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                        using (var rd = cmdPrev.ExecuteReader())
                        {
                            if (rd.Read()) { idPrev = rd.GetInt32(0); versionPrev = rd.GetInt32(1); }
                        }
                    }

                    if (idPrev > 0)
                    {
                        using (var cmdDes = new SqlCommand("UPDATE dbo.GTRentaEmpresaDocContable SET EsActivo = 0 WHERE Id = @id", cn, tx))
                        {
                            cmdDes.Parameters.Add("@id", SqlDbType.Int).Value = idPrev;
                            cmdDes.ExecuteNonQuery();
                        }
                    }

                    int nuevoId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTRentaEmpresaDocContable
                        (OrdenId, VentaId, AnioFiscal, Categoria, CodigoTipo, NombreTipo, NombreArchivo, RutaArchivo,
                         HashSha256, TamanoBytes, EstadoRevision, ObservacionesAnalista, MontoSustentado, EsActivo, Version,
                         UsuarioCarga, UsuarioCargaNombre)
                        OUTPUT inserted.Id
                        VALUES
                        (@oi, @vi, @anio, @cat, @cod, @ntip, @narc, @ruta, @hash, @tam, @estIni, @obs, @monto, 1, @ver, @uc, @ucn)", cn, tx))
                    {
                        cmdIns.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        cmdIns.Parameters.Add("@vi", SqlDbType.Int).Value = ventaId;
                        cmdIns.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                        cmdIns.Parameters.Add("@cat", SqlDbType.NVarChar, 30).Value = def.Categoria;
                        cmdIns.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                        cmdIns.Parameters.Add("@ntip", SqlDbType.NVarChar, 140).Value = def.Nombre;
                        cmdIns.Parameters.Add("@narc", SqlDbType.NVarChar, 260).Value = limpio;
                        cmdIns.Parameters.Add("@ruta", SqlDbType.NVarChar, 500).Value = rutaRel;
                        cmdIns.Parameters.Add("@hash", SqlDbType.Char, 64).Value = hash;
                        cmdIns.Parameters.Add("@tam", SqlDbType.BigInt).Value = (long)bytes.Length;
                        cmdIns.Parameters.Add("@estIni", SqlDbType.VarChar, 20).Value = estadoInicialDoc;
                        cmdIns.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (object)(obsFinal.Length > 1000 ? obsFinal.Substring(0, 1000) : obsFinal);
                        var pMon = cmdIns.Parameters.Add("@monto", SqlDbType.Decimal); pMon.Precision = 18; pMon.Scale = 2; pMon.Value = (object)montoFinal ?? DBNull.Value;
                        cmdIns.Parameters.Add("@ver", SqlDbType.Int).Value = versionPrev + 1;
                        cmdIns.Parameters.Add("@uc", SqlDbType.Int).Value = usuarioId;
                        cmdIns.Parameters.Add("@ucn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                        nuevoId = Convert.ToInt32(cmdIns.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    foreach (var reg in registros)
                    {
                        using (var cmdReg = new SqlCommand(@"
                            INSERT INTO dbo.GTRentaEmpresaRegistroContable
                            (DocumentoContableId, OrdenId, AnioFiscal, CodigoTipo, CuentaCodigo, CuentaNombre,
                             FechaMovimiento, NumeroComprobante, IdentificacionEmisor, Descripcion, Debito, Credito, Saldo, Validado, Observacion)
                            VALUES
                            (@docId, @oi, @anio, @cod, @ccod, @cnom, @fec, @comp, @emi, @desc, @deb, @cred, @sal, 0, @obs)", cn, tx))
                        {
                            cmdReg.Parameters.Add("@docId", SqlDbType.Int).Value = nuevoId;
                            cmdReg.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                            cmdReg.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                            cmdReg.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                            cmdReg.Parameters.Add("@ccod", SqlDbType.NVarChar, 50).Value = (object)reg.CuentaCodigo ?? DBNull.Value;
                            cmdReg.Parameters.Add("@cnom", SqlDbType.NVarChar, 200).Value = (object)reg.CuentaNombre ?? DBNull.Value;
                            cmdReg.Parameters.Add("@fec", SqlDbType.Date).Value = (object)reg.FechaMovimiento ?? DBNull.Value;
                            cmdReg.Parameters.Add("@comp", SqlDbType.NVarChar, 80).Value = (object)reg.NumeroComprobante ?? DBNull.Value;
                            cmdReg.Parameters.Add("@emi", SqlDbType.NVarChar, 20).Value = (object)reg.IdentificacionEmisor ?? DBNull.Value;
                            cmdReg.Parameters.Add("@desc", SqlDbType.NVarChar, 400).Value = (object)reg.Descripcion ?? DBNull.Value;
                            var pDeb = cmdReg.Parameters.Add("@deb", SqlDbType.Decimal); pDeb.Precision = 18; pDeb.Scale = 2; pDeb.Value = reg.Debito;
                            var pCre = cmdReg.Parameters.Add("@cred", SqlDbType.Decimal); pCre.Precision = 18; pCre.Scale = 2; pCre.Value = reg.Credito;
                            var pSal = cmdReg.Parameters.Add("@sal", SqlDbType.Decimal); pSal.Precision = 18; pSal.Scale = 2; pSal.Value = reg.Saldo;
                            cmdReg.Parameters.Add("@obs", SqlDbType.NVarChar, 400).Value = (object)reg.Observacion ?? DBNull.Value;
                            cmdReg.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                    if (analisis != null)
                    {
                        analisis.DocumentoContableId = nuevoId;
                        RentaDocumentosInteligenciaService.GuardarAnalisis(analisis);
                    }
                    return nuevoId;
                }
            }
        }

        public static void ActualizarRevisionDocumento(
            int ordenId,
            int ventaId,
            int anioFiscal,
            string codigoTipo,
            string nuevoEstado,
            string justificacionNoAplica,
            string observaciones,
            decimal? montoSustentado,
            int usuarioId,
            string usuarioNombre)
        {
            string est = (nuevoEstado ?? string.Empty).Trim().ToUpperInvariant();
            if (!EstadosPermitidos.Contains(est))
                throw new InvalidOperationException("Estado de revisión no válido: " + nuevoEstado);
            if (est == EstadoNoAplica && string.IsNullOrWhiteSpace(justificacionNoAplica))
                throw new InvalidOperationException("Debe ingresar una justificación cuando el documento se marca como NO_APLICA.");

            var def = CatalogoDocumentos.FirstOrDefault(x => string.Equals(x.Codigo, codigoTipo, StringComparison.OrdinalIgnoreCase));
            if (def == null) throw new InvalidOperationException("Tipo de documento no reconocido.");

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null))
                    throw new InvalidOperationException("Falta ejecutar el script db/20261202_001_renta_empresas_flujo_contable.sql en SQL Server.");

                using (var tx = cn.BeginTransaction())
                {
                    int docId = 0;
                    using (var cmdFind = new SqlCommand(@"
                        SELECT TOP (1) Id FROM dbo.GTRentaEmpresaDocContable WITH (UPDLOCK, HOLDLOCK)
                        WHERE OrdenId = @oi AND AnioFiscal = @anio AND CodigoTipo = @cod AND EsActivo = 1", cn, tx))
                    {
                        cmdFind.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                        cmdFind.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                        cmdFind.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                        object res = cmdFind.ExecuteScalar();
                        if (res != null && res != DBNull.Value) docId = Convert.ToInt32(res, CultureInfo.InvariantCulture);
                    }

                    if (docId == 0)
                    {
                        if (est == EstadoValidado)
                            throw new InvalidOperationException("No se puede marcar como VALIDADO un documento que aún no ha sido cargado.");

                        using (var cmdIns = new SqlCommand(@"
                            INSERT INTO dbo.GTRentaEmpresaDocContable
                            (OrdenId, VentaId, AnioFiscal, Categoria, CodigoTipo, NombreTipo, EstadoRevision,
                             JustificacionNoAplica, ObservacionesAnalista, MontoSustentado, EsActivo, Version,
                             UsuarioRevisa, UsuarioRevisaNombre, FechaRevision)
                            VALUES
                            (@oi, @vi, @anio, @cat, @cod, @ntip, @est, @just, @obs, @monto, 1, 1, @ur, @urn, SYSUTCDATETIME())", cn, tx))
                        {
                            cmdIns.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                            cmdIns.Parameters.Add("@vi", SqlDbType.Int).Value = ventaId;
                            cmdIns.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                            cmdIns.Parameters.Add("@cat", SqlDbType.NVarChar, 30).Value = def.Categoria;
                            cmdIns.Parameters.Add("@cod", SqlDbType.NVarChar, 40).Value = def.Codigo;
                            cmdIns.Parameters.Add("@ntip", SqlDbType.NVarChar, 140).Value = def.Nombre;
                            cmdIns.Parameters.Add("@est", SqlDbType.VarChar, 20).Value = est;
                            cmdIns.Parameters.Add("@just", SqlDbType.NVarChar, 500).Value = (object)(justificacionNoAplica ?? string.Empty).Trim();
                            cmdIns.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (object)(observaciones ?? string.Empty).Trim();
                            var pMon = cmdIns.Parameters.Add("@monto", SqlDbType.Decimal); pMon.Precision = 18; pMon.Scale = 2; pMon.Value = (object)montoSustentado ?? DBNull.Value;
                            cmdIns.Parameters.Add("@ur", SqlDbType.Int).Value = usuarioId;
                            cmdIns.Parameters.Add("@urn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                            cmdIns.ExecuteNonQuery();
                        }
                    }
                    else
                    {
                        using (var cmdUpd = new SqlCommand(@"
                            UPDATE dbo.GTRentaEmpresaDocContable
                            SET EstadoRevision = @est,
                                JustificacionNoAplica = @just,
                                ObservacionesAnalista = @obs,
                                MontoSustentado = COALESCE(@monto, MontoSustentado),
                                UsuarioRevisa = @ur,
                                UsuarioRevisaNombre = @urn,
                                FechaRevision = SYSUTCDATETIME()
                            WHERE Id = @id", cn, tx))
                        {
                            cmdUpd.Parameters.Add("@est", SqlDbType.VarChar, 20).Value = est;
                            cmdUpd.Parameters.Add("@just", SqlDbType.NVarChar, 500).Value = (object)(justificacionNoAplica ?? string.Empty).Trim();
                            cmdUpd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (object)(observaciones ?? string.Empty).Trim();
                            var pMon = cmdUpd.Parameters.Add("@monto", SqlDbType.Decimal); pMon.Precision = 18; pMon.Scale = 2; pMon.Value = (object)montoSustentado ?? DBNull.Value;
                            cmdUpd.Parameters.Add("@ur", SqlDbType.Int).Value = usuarioId;
                            cmdUpd.Parameters.Add("@urn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                            cmdUpd.Parameters.Add("@id", SqlDbType.Int).Value = docId;
                            cmdUpd.ExecuteNonQuery();
                        }
                    }

                    tx.Commit();
                }
            }
        }

        public static List<ValidacionContablePeriodoDto> CalcularValidacionesYResumen(
            MatrizAnalisisRentaDto matriz,
            List<DocContableRentaDto> docsContables,
            List<RegistroContableRentaDto> registros)
        {
            var resultado = new List<ValidacionContablePeriodoDto>();
            if (matriz == null) return resultado;

            for (int idx = 0; idx < matriz.Periodos.Count; idx++)
            {
                int anio = matriz.Periodos[idx];
                matriz.ResumenPorAnio.TryGetValue(anio, out var resAnio);
                var docsAnio = docsContables.Where(d => d.AnioFiscal == anio).ToList();

                decimal MontoDocValidado(string cod)
                {
                    var d = docsAnio.FirstOrDefault(x => x.CodigoTipo == cod && x.EstadoRevision == EstadoValidado);
                    return d != null && d.MontoSustentado.HasValue ? d.MontoSustentado.Value : 0m;
                }

                decimal MontoDocCargado(string cod)
                {
                    var d = docsAnio.FirstOrDefault(x => x.CodigoTipo == cod);
                    return d != null && d.MontoSustentado.HasValue ? d.MontoSustentado.Value : 0m;
                }

                decimal retComp = registros
                    .Where(r => r.AnioFiscal == anio && r.CodigoTipo == "COMPROBANTES_RETENCION")
                    .Sum(r => r.Saldo != 0m ? Math.Abs(r.Saldo) : Math.Max(r.Debito, r.Credito));
                if (retComp == 0m) retComp = MontoDocCargado("COMPROBANTES_RETENCION");

                decimal retMayor = MontoDocCargado("MAYOR_RETENCIONES_IR");
                decimal retSustValidado = MontoDocValidado("MAYOR_RETENCIONES_IR");
                decimal compValidado = MontoDocValidado("COMPROBANTES_RETENCION");
                decimal retSust = retSustValidado > 0m && compValidado > 0m
                    ? Math.Min(retSustValidado, compValidado)
                    : Math.Max(retSustValidado, compValidado);

                decimal credAntMayor = MontoDocCargado("MAYOR_CREDITO_ANT");
                decimal credAntSust = MontoDocValidado("MAYOR_CREDITO_ANT");
                decimal credIsdSust = MontoDocValidado("MAYOR_ISD");
                decimal compSust = MontoDocValidado("ASIENTO_COMPENSACION");

                decimal impCausado = resAnio != null ? resAnio.ImpuestoCausadoAjustado : 0m;
                decimal retDecl = resAnio != null ? resAnio.RetencionesDeclarado : 0m;
                decimal credAntDecl = resAnio != null ? resAnio.CreditoAniosAntDeclarado : 0m;
                decimal credIsdDecl = resAnio != null ? resAnio.CreditoIsdDeclarado : 0m;
                decimal saldoDecl = resAnio != null ? resAnio.SaldoFavorDeclarado : 0m;

                decimal totalCreditosSust = retSust + credAntSust + credIsdSust + compSust;
                decimal saldoVerificado = Math.Max(0m, totalCreditosSust - impCausado);
                decimal valorRec = saldoVerificado > 0m
                    ? saldoVerificado
                    : (resAnio != null ? resAnio.SaldoFavorCalculado : 0m);

                var item = new ValidacionContablePeriodoDto
                {
                    AnioFiscal = anio,
                    ImpuestoCausado = impCausado,
                    RetencionesDeclaradas = retDecl,
                    RetencionesMayor = retMayor,
                    RetencionesComprobantes = retComp,
                    RetencionesSustentadas = retSust,
                    CreditoAniosAntDeclarado = credAntDecl,
                    CreditoAniosAntMayor = credAntMayor,
                    CreditoAniosAntSustentado = credAntSust,
                    CreditoIsdDeclarado = credIsdDecl,
                    CreditoIsdSustentado = credIsdSust,
                    CompensacionesSustentadas = compSust,
                    TotalCreditosSustentados = totalCreditosSust,
                    SaldoFavorDeclarado = saldoDecl,
                    SaldoFavorVerificado = saldoVerificado,
                    ValorRecuperableRecomendado = valorRec
                };

                if (!matriz.DocumentosPorAnio.ContainsKey(anio))
                    item.Alertas.Add("Falta cargar la declaración F101 del ejercicio " + anio + ".");
                if (retDecl > 0m && retMayor > 0m && Math.Abs(retDecl - retMayor) > 0.01m)
                    item.Alertas.Add("Diferencia entre retenciones declaradas (857) y libro mayor ($ " + (retDecl - retMayor).ToString("N2", CultureInfo.InvariantCulture) + ").");
                if (retMayor > 0m && retComp > 0m && Math.Abs(retMayor - retComp) > 0.01m)
                    item.Alertas.Add("Diferencia entre libro mayor de retenciones y comprobantes ($ " + (retMayor - retComp).ToString("N2", CultureInfo.InvariantCulture) + ").");
                if (retDecl > 0m && retSust == 0m)
                    item.Alertas.Add("Retenciones declaradas pendientes de validación documental (Mayor / Comprobantes en estado VALIDADO).");
                if (credAntDecl > 0m && credAntSust == 0m)
                    item.Alertas.Add("Crédito tributario de años anteriores sin libro mayor validado.");
                if (idx > 0)
                {
                    int anioAnt = matriz.Periodos[idx - 1];
                    if (matriz.ResumenPorAnio.TryGetValue(anioAnt, out var resPrev)
                        && resPrev.SaldoFavorDeclarado > 0m
                        && Math.Abs(credAntDecl - resPrev.SaldoFavorDeclarado) > 0.01m)
                    {
                        item.Alertas.Add("Arrastre de crédito tributario (" + credAntDecl.ToString("N2", CultureInfo.InvariantCulture)
                            + ") difiere del saldo a favor del ejercicio " + anioAnt + " (" + resPrev.SaldoFavorDeclarado.ToString("N2", CultureInfo.InvariantCulture) + ").");
                    }
                }
                var compDoc = docsAnio.FirstOrDefault(x => x.CodigoTipo == "ASIENTO_COMPENSACION");
                if (compDoc != null && compDoc.EstadoRevision != EstadoValidado && compDoc.EstadoRevision != EstadoNoAplica)
                    item.Alertas.Add("Asiento de compensación cargado requiere revisión explícita del analista.");

                resultado.Add(item);
            }
            return resultado;
        }

        public static CierreRentaEmpresasDto ObtenerCierre(int ordenId)
        {
            if (ordenId <= 0) return new CierreRentaEmpresasDto();
            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null)) return new CierreRentaEmpresasDto { OrdenId = ordenId };
                using (var cmd = new SqlCommand(@"
                    SELECT TOP (1) OrdenId, VentaId, ValorRecuperableSustentado, DiferenciasPendientes,
                           ObservacionCierre, EsCerrado, UsuarioCierreNombre, FechaCierre
                    FROM dbo.GTRentaEmpresaCierreFlujo WITH (NOLOCK) WHERE OrdenId = @oi", cn))
                {
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = ordenId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (!rd.Read()) return new CierreRentaEmpresasDto { OrdenId = ordenId };
                        return new CierreRentaEmpresasDto
                        {
                            OrdenId = rd.GetInt32(0),
                            VentaId = rd.GetInt32(1),
                            ValorRecuperableSustentado = rd.GetDecimal(2),
                            DiferenciasPendientes = rd.GetInt32(3),
                            ObservacionCierre = rd.IsDBNull(4) ? string.Empty : rd.GetString(4),
                            EsCerrado = rd.GetBoolean(5),
                            UsuarioCierreNombre = rd.IsDBNull(6) ? string.Empty : rd.GetString(6),
                            FechaCierre = rd.IsDBNull(7) ? (DateTime?)null : rd.GetDateTime(7)
                        };
                    }
                }
            }
        }

        public static void CerrarYFinalizarAnalisis(
            ContextoOrdenRentaFlujoDto ctx,
            decimal valorRecuperableFinal,
            string observacionCierre,
            int usuarioId,
            string usuarioNombre,
            string raizAplicacion)
        {
            if (ctx == null || ctx.OrdenId <= 0 || ctx.VentaId <= 0)
                throw new InvalidOperationException("Contexto de orden no válido.");
            if (valorRecuperableFinal <= 0m)
                throw new InvalidOperationException("El valor recuperable sustentado debe ser mayor a cero para cerrar el análisis.");

            var matriz = AnalisisDocumentalRentaService.ObtenerMatriz(
                AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId, ctx.Periodos, ctx.ServicioId);
            foreach (int anio in ctx.Periodos)
            {
                if (!matriz.DocumentosPorAnio.ContainsKey(anio))
                    throw new InvalidOperationException("Falta cargar la declaración F101 del ejercicio " + anio + " antes de cerrar.");
            }

            var docs = ListarDocumentosContables(ctx.OrdenId);
            foreach (var def in CatalogoDocumentos.Where(d => d.ObligatorioPorDefecto))
            {
                if (def.PorEjercicio)
                {
                    foreach (int anio in ctx.Periodos)
                    {
                        var doc = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo && x.AnioFiscal == anio);
                        if (doc == null || (doc.EstadoRevision != EstadoValidado && doc.EstadoRevision != EstadoNoAplica))
                            throw new InvalidOperationException("Documento obligatorio pendiente de validación: " + def.Nombre + " (" + anio + ").");
                    }
                }
                else
                {
                    var doc = docs.FirstOrDefault(x => x.CodigoTipo == def.Codigo);
                    if (doc == null || (doc.EstadoRevision != EstadoValidado && doc.EstadoRevision != EstadoNoAplica))
                        throw new InvalidOperationException("Documento obligatorio pendiente de validación: " + def.Nombre + ".");
                }
            }

            var infWord = RentaInformeDiagnosticoWordService.ObtenerInformeActivo(AnalisisDocumentalRentaService.OrigenOrden, ctx.OrdenId);
            bool tieneEscrito = docs.Any(d => d.CodigoTipo == "ESCRITO_INICIAL_RENTA" || d.CodigoTipo == "ESCRITO_INICIAL_FIRMADO");
            if ((infWord == null || infWord.Contenido == null || infWord.Contenido.Length == 0) && !tieneEscrito)
                throw new InvalidOperationException("Debe generar el Escrito Inicial de Reclamo o el Informe de Diagnóstico antes de cerrar.");

            var regsActuales = ListarRegistrosContables(ctx.OrdenId);
            var validaciones = CalcularValidacionesYResumen(matriz, docs, regsActuales);
            var analisisPorDoc = RentaDocumentosInteligenciaService.ListarAnalisisActivosPorOrden(ctx.OrdenId);
            var conciliaciones = RentaDocumentosInteligenciaService.ConstruirMatrizConciliacion(matriz, docs, regsActuales, analisisPorDoc);
            int difConciliacion = conciliaciones.Count(c => c.Estado == "CON_DIFERENCIA");
            if (difConciliacion > 0 && string.IsNullOrWhiteSpace(observacionCierre))
                throw new InvalidOperationException("Existen " + difConciliacion + " diferencia(s) en la matriz de conciliación documental. Registre una justificación en el cierre antes de finalizar.");
            int difPendientes = validaciones.Sum(v => v.Alertas.Count) + difConciliacion;

            using (var cn = new SqlConnection(AnalisisDocumentalRentaService.CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null))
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
                    var pVal = cmdUpd.Parameters.Add("@val", SqlDbType.Decimal); pVal.Precision = 18; pVal.Scale = 2; pVal.Value = valorRecuperableFinal;
                    cmdUpd.Parameters.Add("@dif", SqlDbType.Int).Value = difPendientes;
                    cmdUpd.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (object)(observacionCierre ?? string.Empty).Trim();
                    cmdUpd.Parameters.Add("@uc", SqlDbType.Int).Value = usuarioId;
                    cmdUpd.Parameters.Add("@ucn", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                    cmdUpd.ExecuteNonQuery();
                }
            }

            RentaInformeDiagnosticoWordService.MarcarEnviadoComercial(infWord.Id, usuarioId, usuarioNombre);
            RentaInformeDiagnosticoWordService.RegistrarEnCliente360PorOrden(ctx.OrdenId, ctx.VentaId, infWord.Id, usuarioId, raizAplicacion);
            OrdenesDevolucionesGestionService.GestionarAnalisisRenta(ctx.VentaId, usuarioId, true);
        }

        private static List<RegistroContableRentaDto> ExtraerRegistrosExcel(byte[] bytes, int anioFiscal, string codigoTipo)
        {
            var lista = new List<RegistroContableRentaDto>();
            try
            {
                using (var ms = new MemoryStream(bytes, false))
                using (var pkg = new ExcelPackage(ms))
                {
                    var ws = pkg.Workbook.Worksheets.FirstOrDefault();
                    if (ws == null || ws.Dimension == null) return lista;

                    int maxRow = Math.Min(ws.Dimension.End.Row, 2000);
                    int maxCol = Math.Min(ws.Dimension.End.Column, 20);
                    for (int r = 2; r <= maxRow; r++)
                    {
                        string c1 = Convert.ToString(ws.Cells[r, 1].Value ?? "").Trim();
                        string c2 = maxCol >= 2 ? Convert.ToString(ws.Cells[r, 2].Value ?? "").Trim() : "";
                        string c3 = maxCol >= 3 ? Convert.ToString(ws.Cells[r, 3].Value ?? "").Trim() : "";
                        if (string.IsNullOrEmpty(c1) && string.IsNullOrEmpty(c2) && string.IsNullOrEmpty(c3)) continue;

                        decimal deb = 0m, cred = 0m, sal = 0m;
                        DateTime? fec = null;
                        for (int c = 1; c <= maxCol; c++)
                        {
                            object val = ws.Cells[r, c].Value;
                            if (val == null) continue;
                            string hdr = Convert.ToString(ws.Cells[1, c].Value ?? "").Trim().ToUpperInvariant();
                            if (!fec.HasValue && val is DateTime dt) fec = dt;
                            else if (decimal.TryParse(Convert.ToString(val, CultureInfo.InvariantCulture), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal num))
                            {
                                if (hdr.Contains("DEB") || hdr.Contains("CARG")) deb += num;
                                else if (hdr.Contains("CRED") || hdr.Contains("ABON")) cred += num;
                                else if (hdr.Contains("SALD") || hdr.Contains("VAL") || hdr.Contains("RET") || hdr.Contains("TOT") || hdr.Contains("IMP")) sal += num;
                            }
                        }

                        if (deb == 0m && cred == 0m && sal == 0m && string.IsNullOrEmpty(c2)) continue;
                        lista.Add(new RegistroContableRentaDto
                        {
                            AnioFiscal = anioFiscal,
                            CodigoTipo = codigoTipo,
                            CuentaCodigo = c1.Length > 50 ? c1.Substring(0, 50) : c1,
                            CuentaNombre = c2.Length > 200 ? c2.Substring(0, 200) : c2,
                            FechaMovimiento = fec,
                            NumeroComprobante = c3.Length > 80 ? c3.Substring(0, 80) : c3,
                            Descripcion = (c2 + " " + c3).Trim(),
                            Debito = decimal.Round(deb, 2),
                            Credito = decimal.Round(cred, 2),
                            Saldo = decimal.Round(sal != 0m ? sal : (deb - cred), 2)
                        });
                    }
                }
            }
            catch
            {
                // Si el Excel tiene formato libre, conservar archivo original sin bloquear carga
            }
            return lista;
        }
    }
}
