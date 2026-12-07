using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public sealed class DocumentoRentaResumenDto
    {
        public int Id { get; set; }
        public int AnioFiscal { get; set; }
        public string RucExtraido { get; set; }
        public string RazonSocialExtraida { get; set; }
        public string TipoFormulario { get; set; }
        public string TipoDeclaracion { get; set; }
        public string NumeroSerial { get; set; }
        public string CodigoVerificador { get; set; }
        public DateTime? FechaRecaudacion { get; set; }
        public string NombreArchivo { get; set; }
        public string OrigenLectura { get; set; }
        public string EstadoValidacion { get; set; }
        public string ObservacionesValidacion { get; set; }
        public DateTime FechaCarga { get; set; }
    }

    public sealed class CeldaCasilleroPeriodoDto
    {
        public int AnioFiscal { get; set; }
        public int? DocumentoId { get; set; }
        public decimal? ValorDeclarado { get; set; }
        public bool RequiereRevision { get; set; }
        public string OrigenDato { get; set; }
        public decimal? ValorAjustado { get; set; }
        public decimal? Diferencia
        {
            get
            {
                if (!ValorAjustado.HasValue && !ValorDeclarado.HasValue) return null;
                decimal d = ValorDeclarado ?? 0m;
                decimal a = ValorAjustado ?? d;
                return a - d;
            }
        }
        public bool FueModificado
        {
            get { return ValorAjustado.HasValue && (!ValorDeclarado.HasValue || ValorAjustado.Value != ValorDeclarado.Value); }
        }
        public string Observacion { get; set; }
        public string UsuarioModificaNombre { get; set; }
        public DateTime? FechaModificacion { get; set; }
    }

    public sealed class FilaMatrizRentaDto
    {
        public string Casillero { get; set; }
        public string Descripcion { get; set; }
        public bool EsCalculado { get; set; }
        public bool EsEditableAnalista { get; set; }
        public string CondicionVigencia { get; set; }
        public Dictionary<int, CeldaCasilleroPeriodoDto> PorAnio { get; private set; }

        public FilaMatrizRentaDto()
        {
            PorAnio = new Dictionary<int, CeldaCasilleroPeriodoDto>();
        }
    }

    public sealed class ResumenCalculoPeriodoRentaDto
    {
        public int AnioFiscal { get; set; }
        public decimal ImpuestoCausadoDeclarado { get; set; }
        public decimal RetencionesDeclarado { get; set; }
        public decimal CreditoAniosAntDeclarado { get; set; }
        public decimal CreditoIsdDeclarado { get; set; }
        public decimal SaldoFavorDeclarado { get; set; }
        public decimal ImpuestoCausadoAjustado { get; set; }
        public decimal RetencionesAjustado { get; set; }
        public decimal CreditoAniosAntAjustado { get; set; }
        public decimal CreditoIsdAjustado { get; set; }
        public decimal SaldoFavorCalculado { get; set; }
        public decimal ImpuestoPagarCalculado { get; set; }
        public decimal DiferenciaSaldoFavor { get { return SaldoFavorCalculado - SaldoFavorDeclarado; } }
    }

    public sealed class MatrizAnalisisRentaDto
    {
        public string OrigenTipo { get; set; }
        public int OrigenId { get; set; }
        public int ServicioId { get; set; }
        public TipoContribuyenteRenta TipoContribuyente { get; set; }
        public List<int> Periodos { get; private set; }
        public Dictionary<int, DocumentoRentaResumenDto> DocumentosPorAnio { get; private set; }
        public List<FilaMatrizRentaDto> Filas { get; private set; }
        public Dictionary<int, ResumenCalculoPeriodoRentaDto> ResumenPorAnio { get; private set; }
        public bool TablasDisponibles { get; set; }

        public MatrizAnalisisRentaDto()
        {
            Periodos = new List<int>();
            DocumentosPorAnio = new Dictionary<int, DocumentoRentaResumenDto>();
            Filas = new List<FilaMatrizRentaDto>();
            ResumenPorAnio = new Dictionary<int, ResumenCalculoPeriodoRentaDto>();
        }
    }

    public sealed class AjusteAnalistaInputDto
    {
        public int AnioFiscal { get; set; }
        public string Casillero { get; set; }
        public decimal? ValorAjustado { get; set; }
        public string Observacion { get; set; }
    }

    /// <summary>
    /// Servicio de persistencia, trazabilidad y cálculo de dos pestañas (Declaración SRI vs Análisis y Ajustes)
    /// para Reclamo de Renta Empresas en Flujo A (ORDEN) y Flujo B (PREANALISIS).
    /// </summary>
    public static class AnalisisDocumentalRentaService
    {
        public const string OrigenOrden = "ORDEN";
        public const string OrigenPreanalisis = "PREANALISIS";

        internal static string CadenaConexion
        {
            get
            {
                var conn = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
                if (conn != null && !string.IsNullOrWhiteSpace(conn.ConnectionString))
                    return conn.ConnectionString;
                return "Data Source=localhost;Initial Catalog=db_aab800_numerosacesores;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;MultipleActiveResultSets=True;";
            }
        }

        public static bool TablasExisten()
        {
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                return TablasExisten(cn, null);
            }
        }

        private static bool TablasExisten(SqlConnection cn, SqlTransaction tx)
        {
            using (var cmd = new SqlCommand(@"
                SELECT CASE WHEN OBJECT_ID(N'dbo.GTRentaDeclaracionDocumento', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.GTRentaCasilleroExtraido', N'U') IS NOT NULL
                             AND OBJECT_ID(N'dbo.GTRentaAnalisisAjuste', N'U') IS NOT NULL
                            THEN 1 ELSE 0 END", cn, tx))
                return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) == 1;
        }

        public static int GuardarDeclaracionYCasilleros(
            string origenTipo,
            int origenId,
            int servicioId,
            int anioFiscal,
            ResultadoExtraccionDeclaracionRenta extraccion,
            int usuarioId,
            string usuarioNombre,
            bool permitirReemplazo)
        {
            if (extraccion == null || !extraccion.EsValido)
                throw new InvalidOperationException("La declaración PDF presenta errores de validación y no puede guardarse.");

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null))
                    throw new InvalidOperationException("Falta ejecutar el script db/20261201_002_renta_analisis_documental.sql en SQL Server.");

                using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                {
                    using (var cmdDup = new SqlCommand(@"
                        SELECT TOP (1) Id, AnioFiscal FROM dbo.GTRentaDeclaracionDocumento WITH (UPDLOCK, HOLDLOCK)
                        WHERE OrigenTipo = @ot AND OrigenId = @oi AND HashSha256 = @hash AND EsActivo = 1", cn, tx))
                    {
                        cmdDup.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                        cmdDup.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                        cmdDup.Parameters.Add("@hash", SqlDbType.Char, 64).Value = extraccion.HashSha256;
                        using (var rd = cmdDup.ExecuteReader())
                        {
                            if (rd.Read())
                                throw new InvalidOperationException("Este mismo archivo PDF ya fue procesado para el ejercicio " + rd.GetInt32(1) + ". No se permiten documentos duplicados.");
                        }
                    }

                    int? docAnteriorId = null;
                    string tipoAnterior = null;
                    using (var cmdAct = new SqlCommand(@"
                        SELECT TOP (1) Id, TipoDeclaracion FROM dbo.GTRentaDeclaracionDocumento WITH (UPDLOCK, HOLDLOCK)
                        WHERE OrigenTipo = @ot AND OrigenId = @oi AND AnioFiscal = @anio AND EsActivo = 1", cn, tx))
                    {
                        cmdAct.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                        cmdAct.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                        cmdAct.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                        using (var rd = cmdAct.ExecuteReader())
                        {
                            if (rd.Read())
                            {
                                docAnteriorId = rd.GetInt32(0);
                                tipoAnterior = rd.IsDBNull(1) ? "" : rd.GetString(1);
                            }
                        }
                    }

                    if (docAnteriorId.HasValue && !permitirReemplazo)
                    {
                        throw new InvalidOperationException("Ya existe una declaración activa (" + tipoAnterior + ") para el ejercicio " + anioFiscal + ". Marque la opción de reemplazo autorizado / sustitutiva para sustituirla sin mezclar datos.");
                    }

                    bool tienePendientes = extraccion.Casilleros.Any(c => c.RequiereRevision);
                    string estadoVal = tienePendientes ? "PENDIENTE_REVISION" : "VALIDO";
                    string obsVal = extraccion.Advertencias.Count > 0 ? string.Join(" | ", extraccion.Advertencias.Take(5)) : null;

                    if (docAnteriorId.HasValue)
                    {
                        using (var cmdDes = new SqlCommand(@"
                            UPDATE dbo.GTRentaDeclaracionDocumento
                            SET EsActivo = 0, EstadoValidacion = 'REEMPLAZADO'
                            WHERE Id = @id", cn, tx))
                        {
                            cmdDes.Parameters.Add("@id", SqlDbType.Int).Value = docAnteriorId.Value;
                            cmdDes.ExecuteNonQuery();
                        }
                    }

                    int nuevoDocId;
                    using (var cmdIns = new SqlCommand(@"
                        INSERT INTO dbo.GTRentaDeclaracionDocumento
                        (OrigenTipo, OrigenId, ServicioId, AnioFiscal, RucExtraido, RazonSocialExtraida,
                         TipoFormulario, TipoDeclaracion, NumeroSerial, CodigoVerificador, FechaRecaudacion,
                         NombreArchivo, HashSha256, Contenido, OrigenLectura, EstadoValidacion,
                         ObservacionesValidacion, EsActivo, UsuarioCarga)
                        OUTPUT inserted.Id
                        VALUES
                        (@ot, @oi, @srv, @anio, @ruc, @razon, @form, @tdec, @serial, @verif, @frec,
                         @nom, @hash, @cont, @orig, @est, @obs, 1, @usr)", cn, tx))
                    {
                        cmdIns.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                        cmdIns.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                        cmdIns.Parameters.Add("@srv", SqlDbType.Int).Value = servicioId;
                        cmdIns.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                        cmdIns.Parameters.Add("@ruc", SqlDbType.VarChar, 20).Value = (object)extraccion.RucExtraido ?? DBNull.Value;
                        cmdIns.Parameters.Add("@razon", SqlDbType.NVarChar, 250).Value = (object)extraccion.RazonSocialExtraida ?? DBNull.Value;
                        cmdIns.Parameters.Add("@form", SqlDbType.VarChar, 30).Value = (object)extraccion.TipoFormulario ?? DBNull.Value;
                        cmdIns.Parameters.Add("@tdec", SqlDbType.VarChar, 20).Value = (object)extraccion.TipoDeclaracion ?? DBNull.Value;
                        cmdIns.Parameters.Add("@serial", SqlDbType.VarChar, 40).Value = (object)extraccion.NumeroSerial ?? DBNull.Value;
                        cmdIns.Parameters.Add("@verif", SqlDbType.VarChar, 60).Value = (object)extraccion.CodigoVerificador ?? DBNull.Value;
                        cmdIns.Parameters.Add("@frec", SqlDbType.Date).Value = (object)extraccion.FechaRecaudacion ?? DBNull.Value;
                        cmdIns.Parameters.Add("@nom", SqlDbType.NVarChar, 255).Value = extraccion.NombreArchivo;
                        cmdIns.Parameters.Add("@hash", SqlDbType.Char, 64).Value = extraccion.HashSha256;
                        cmdIns.Parameters.Add("@cont", SqlDbType.VarBinary, -1).Value = extraccion.BytesPdf;
                        cmdIns.Parameters.Add("@orig", SqlDbType.VarChar, 20).Value = extraccion.OrigenLectura;
                        cmdIns.Parameters.Add("@est", SqlDbType.VarChar, 30).Value = estadoVal;
                        cmdIns.Parameters.Add("@obs", SqlDbType.NVarChar, 1000).Value = (object)obsVal ?? DBNull.Value;
                        cmdIns.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                        nuevoDocId = Convert.ToInt32(cmdIns.ExecuteScalar(), CultureInfo.InvariantCulture);
                    }

                    if (docAnteriorId.HasValue)
                    {
                        using (var cmdLink = new SqlCommand(
                            "UPDATE dbo.GTRentaDeclaracionDocumento SET ReemplazadoPorId = @nuevo WHERE Id = @ant", cn, tx))
                        {
                            cmdLink.Parameters.Add("@nuevo", SqlDbType.Int).Value = nuevoDocId;
                            cmdLink.Parameters.Add("@ant", SqlDbType.Int).Value = docAnteriorId.Value;
                            cmdLink.ExecuteNonQuery();
                        }
                    }

                    foreach (var c in extraccion.Casilleros)
                    {
                        using (var cmdCas = new SqlCommand(@"
                            INSERT INTO dbo.GTRentaCasilleroExtraido
                            (DocumentoId, AnioFiscal, Casillero, Descripcion, ValorDeclarado, RequiereRevision, OrigenDato)
                            VALUES (@doc, @anio, @cas, @desc, @val, @rev, @orig)", cn, tx))
                        {
                            cmdCas.Parameters.Add("@doc", SqlDbType.Int).Value = nuevoDocId;
                            cmdCas.Parameters.Add("@anio", SqlDbType.Int).Value = anioFiscal;
                            cmdCas.Parameters.Add("@cas", SqlDbType.VarChar, 10).Value = c.Casillero;
                            cmdCas.Parameters.Add("@desc", SqlDbType.NVarChar, 300).Value = c.Descripcion;
                            var pVal = cmdCas.Parameters.Add("@val", SqlDbType.Decimal);
                            pVal.Precision = 18;
                            pVal.Scale = 2;
                            pVal.Value = (object)c.ValorDeclarado ?? DBNull.Value;
                            cmdCas.Parameters.Add("@rev", SqlDbType.Bit).Value = c.RequiereRevision;
                            cmdCas.Parameters.Add("@orig", SqlDbType.VarChar, 30).Value = c.OrigenDato;
                            cmdCas.ExecuteNonQuery();
                        }
                    }

                    RegistrarHistorial(cn, tx, origenTipo, origenId, anioFiscal, null,
                        docAnteriorId.HasValue ? "REEMPLAZO_DECLARACION" : "CARGA_DECLARACION",
                        null, null,
                        extraccion.NombreArchivo + " (" + (extraccion.TipoDeclaracion ?? "N/D") + ")",
                        usuarioId, usuarioNombre);

                    tx.Commit();
                    return nuevoDocId;
                }
            }
        }

        public static MatrizAnalisisRentaDto ObtenerMatriz(string origenTipo, int origenId, List<int> periodos)
        {
            return ObtenerMatriz(origenTipo, origenId, periodos, OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId);
        }

        public static MatrizAnalisisRentaDto ObtenerMatriz(string origenTipo, int origenId, List<int> periodos, int servicioId)
        {
            var tipoContribuyente = servicioId == OrdenesDevolucionesService.ServicioReclamoRentaNaturalesId
                ? TipoContribuyenteRenta.PersonaNatural
                : TipoContribuyenteRenta.Sociedad;

            var matriz = new MatrizAnalisisRentaDto
            {
                OrigenTipo = origenTipo,
                OrigenId = origenId,
                ServicioId = servicioId > 0 ? servicioId : OrdenesDevolucionesService.ServicioReclamoRentaEmpresasId,
                TipoContribuyente = tipoContribuyente
            };
            if (periodos != null)
                matriz.Periodos.AddRange(periodos.Distinct().OrderBy(a => a));

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                matriz.TablasDisponibles = TablasExisten(cn, null);
                if (!matriz.TablasDisponibles)
                {
                    ConstruirFilasVacias(matriz);
                    return matriz;
                }

                // 1. Documentos activos
                using (var cmdDoc = new SqlCommand(@"
                    SELECT Id, AnioFiscal, RucExtraido, RazonSocialExtraida, TipoFormulario, TipoDeclaracion,
                           NumeroSerial, CodigoVerificador, FechaRecaudacion, NombreArchivo, OrigenLectura,
                           EstadoValidacion, ObservacionesValidacion, FechaCarga
                    FROM dbo.GTRentaDeclaracionDocumento WITH (NOLOCK)
                    WHERE OrigenTipo = @ot AND OrigenId = @oi AND EsActivo = 1
                    ORDER BY AnioFiscal ASC", cn))
                {
                    cmdDoc.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                    cmdDoc.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                    using (var rd = cmdDoc.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            var d = new DocumentoRentaResumenDto
                            {
                                Id = rd.GetInt32(0),
                                AnioFiscal = rd.GetInt32(1),
                                RucExtraido = rd.IsDBNull(2) ? "" : rd.GetString(2),
                                RazonSocialExtraida = rd.IsDBNull(3) ? "" : rd.GetString(3),
                                TipoFormulario = rd.IsDBNull(4) ? "" : rd.GetString(4),
                                TipoDeclaracion = rd.IsDBNull(5) ? "" : rd.GetString(5),
                                NumeroSerial = rd.IsDBNull(6) ? "" : rd.GetString(6),
                                CodigoVerificador = rd.IsDBNull(7) ? "" : rd.GetString(7),
                                FechaRecaudacion = rd.IsDBNull(8) ? (DateTime?)null : rd.GetDateTime(8),
                                NombreArchivo = rd.GetString(9),
                                OrigenLectura = rd.GetString(10),
                                EstadoValidacion = rd.GetString(11),
                                ObservacionesValidacion = rd.IsDBNull(12) ? "" : rd.GetString(12),
                                FechaCarga = rd.GetDateTime(13)
                            };
                            matriz.DocumentosPorAnio[d.AnioFiscal] = d;
                            if (!matriz.Periodos.Contains(d.AnioFiscal))
                                matriz.Periodos.Add(d.AnioFiscal);
                        }
                    }
                }

                matriz.Periodos.Sort();

                // 2. Casilleros extraídos (Pestaña 1)
                var extraidos = new Dictionary<string, CeldaCasilleroPeriodoDto>(StringComparer.OrdinalIgnoreCase);
                if (matriz.DocumentosPorAnio.Count > 0)
                {
                    var docIds = string.Join(",", matriz.DocumentosPorAnio.Values.Select(x => x.Id));
                    using (var cmdCas = new SqlCommand(
                        "SELECT DocumentoId, AnioFiscal, Casillero, ValorDeclarado, RequiereRevision, OrigenDato " +
                        "FROM dbo.GTRentaCasilleroExtraido WITH (NOLOCK) WHERE DocumentoId IN (" + docIds + ")", cn))
                    using (var rd = cmdCas.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            int docId = rd.GetInt32(0);
                            int anio = rd.GetInt32(1);
                            string cas = rd.GetString(2);
                            extraidos[anio + ":" + cas] = new CeldaCasilleroPeriodoDto
                            {
                                AnioFiscal = anio,
                                DocumentoId = docId,
                                ValorDeclarado = rd.IsDBNull(3) ? (decimal?)null : rd.GetDecimal(3),
                                RequiereRevision = rd.GetBoolean(4),
                                OrigenDato = rd.GetString(5)
                            };
                        }
                    }
                }

                // 3. Ajustes del analista (Pestaña 2)
                var ajustes = new Dictionary<string, Tuple<decimal?, string, string, DateTime>>(StringComparer.OrdinalIgnoreCase);
                using (var cmdAj = new SqlCommand(@"
                    SELECT AnioFiscal, Casillero, ValorAjustado, Observacion, UsuarioModificaNombre, FechaModificacion
                    FROM dbo.GTRentaAnalisisAjuste WITH (NOLOCK)
                    WHERE OrigenTipo = @ot AND OrigenId = @oi", cn))
                {
                    cmdAj.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                    cmdAj.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                    using (var rd = cmdAj.ExecuteReader())
                    {
                        while (rd.Read())
                        {
                            string key = rd.GetInt32(0) + ":" + rd.GetString(1);
                            ajustes[key] = Tuple.Create(
                                rd.IsDBNull(2) ? (decimal?)null : rd.GetDecimal(2),
                                rd.IsDBNull(3) ? "" : rd.GetString(3),
                                rd.IsDBNull(4) ? "" : rd.GetString(4),
                                rd.GetDateTime(5));
                        }
                    }
                }

                // 4. Ensamblar matriz
                string tipoFormNatural = matriz.DocumentosPorAnio.Values.Any(d =>
                    d.TipoFormulario.IndexOf("102", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    d.TipoFormulario.IndexOf("102A", StringComparison.OrdinalIgnoreCase) < 0)
                    ? "102"
                    : (matriz.DocumentosPorAnio.Values.Any(d => d.TipoFormulario.IndexOf("102A", StringComparison.OrdinalIgnoreCase) >= 0) ? "102A" : null);

                foreach (var def in RentaCasilleroCatalogo.ObtenerCatalogoMatriz(matriz.TipoContribuyente, tipoFormNatural))
                {
                    bool aplicaAlgunPeriodo = matriz.Periodos.Count == 0 || matriz.Periodos.Any(p => def.EsVigenteEn(p));
                    if (!aplicaAlgunPeriodo) continue;

                    var fila = new FilaMatrizRentaDto
                    {
                        Casillero = def.Casillero,
                        Descripcion = def.Descripcion,
                        EsCalculado = def.EsCalculado,
                        EsEditableAnalista = def.EsEditableAnalista,
                        CondicionVigencia = def.CondicionVigencia
                    };

                    foreach (int anio in matriz.Periodos)
                    {
                        string key = anio + ":" + def.Casillero;
                        CeldaCasilleroPeriodoDto celda;
                        if (extraidos.TryGetValue(key, out var ex))
                        {
                            celda = ex;
                        }
                        else
                        {
                            celda = new CeldaCasilleroPeriodoDto
                            {
                                AnioFiscal = anio,
                                OrigenDato = def.EsVigenteEn(anio) ? "SIN_DOCUMENTO" : "NO_APLICA_ANIO"
                            };
                        }

                        if (ajustes.TryGetValue(key, out var aj))
                        {
                            celda.ValorAjustado = aj.Item1;
                            celda.Observacion = aj.Item2;
                            celda.UsuarioModificaNombre = aj.Item3;
                            celda.FechaModificacion = aj.Item4;
                        }
                        else if (celda.ValorDeclarado.HasValue)
                        {
                            celda.ValorAjustado = celda.ValorDeclarado;
                        }

                        fila.PorAnio[anio] = celda;
                    }

                    matriz.Filas.Add(fila);
                }

                CalcularResumenes(matriz);
                return matriz;
            }
        }

        private static void ConstruirFilasVacias(MatrizAnalisisRentaDto matriz)
        {
            foreach (var def in RentaCasilleroCatalogo.ObtenerCatalogoMatriz(matriz.TipoContribuyente))
            {
                if (matriz.Periodos.Count > 0 && !matriz.Periodos.Any(p => def.EsVigenteEn(p))) continue;
                var fila = new FilaMatrizRentaDto
                {
                    Casillero = def.Casillero,
                    Descripcion = def.Descripcion,
                    EsCalculado = def.EsCalculado,
                    EsEditableAnalista = def.EsEditableAnalista,
                    CondicionVigencia = def.CondicionVigencia
                };
                foreach (int anio in matriz.Periodos)
                    fila.PorAnio[anio] = new CeldaCasilleroPeriodoDto { AnioFiscal = anio, OrigenDato = "SIN_DOCUMENTO" };
                matriz.Filas.Add(fila);
            }
            CalcularResumenes(matriz);
        }

        private static void CalcularResumenes(MatrizAnalisisRentaDto matriz)
        {
            decimal Valor(string cas, int anio, bool ajustado)
            {
                var f = matriz.Filas.FirstOrDefault(x => x.Casillero == cas);
                if (f == null || !f.PorAnio.TryGetValue(anio, out var c)) return 0m;
                return (ajustado ? (c.ValorAjustado ?? c.ValorDeclarado) : c.ValorDeclarado) ?? 0m;
            }

            foreach (int anio in matriz.Periodos)
            {
                if (matriz.TipoContribuyente == TipoContribuyenteRenta.PersonaNatural)
                {
                    decimal impCausadoBrutoDec = Valor("839", anio, false) + Valor("857", anio, false) + Valor("063", anio, false);
                    decimal rebajaYExoDec = Valor("828", anio, false) + Valor("852", anio, false);
                    decimal impCausadoDec = Math.Max(0m, impCausadoBrutoDec - rebajaYExoDec);

                    decimal impCausadoBrutoAj = Valor("839", anio, true) + Valor("857", anio, true) + Valor("063", anio, true);
                    decimal rebajaYExoAj = Valor("828", anio, true) + Valor("852", anio, true);
                    decimal impCausadoAj = Math.Max(0m, impCausadoBrutoAj - rebajaYExoAj);

                    decimal retAj = Valor("845", anio, true) + Valor("846", anio, true)
                        + Valor("847", anio, true) + Valor("848", anio, true)
                        + Valor("849", anio, true) + Valor("858", anio, true);
                    decimal credAntAj = Valor("850", anio, true);
                    decimal credIsdAj = Valor("851", anio, true);
                    decimal anticiposAj = Valor("840", anio, true) + Valor("843", anio, true);

                    decimal neto = impCausadoAj - retAj - credAntAj - credIsdAj - anticiposAj;
                    matriz.ResumenPorAnio[anio] = new ResumenCalculoPeriodoRentaDto
                    {
                        AnioFiscal = anio,
                        ImpuestoCausadoDeclarado = impCausadoDec,
                        RetencionesDeclarado = Valor("845", anio, false) + Valor("846", anio, false)
                            + Valor("847", anio, false) + Valor("848", anio, false)
                            + Valor("849", anio, false) + Valor("858", anio, false),
                        CreditoAniosAntDeclarado = Valor("850", anio, false),
                        CreditoIsdDeclarado = Valor("851", anio, false),
                        SaldoFavorDeclarado = Valor("869", anio, false) > 0m ? Valor("869", anio, false) : Valor("856", anio, false),
                        ImpuestoCausadoAjustado = impCausadoAj,
                        RetencionesAjustado = retAj,
                        CreditoAniosAntAjustado = credAntAj,
                        CreditoIsdAjustado = credIsdAj,
                        SaldoFavorCalculado = neto < 0m ? Math.Abs(neto) : 0m,
                        ImpuestoPagarCalculado = neto > 0m ? neto : 0m
                    };
                    continue;
                }

                decimal impCausadoAjS = Valor("850", anio, true) + Valor("063", anio, true);
                decimal retAjS = Valor("857", anio, true) + Valor("859", anio, true);
                decimal credAntAjS = Valor("861", anio, true);
                decimal credIsdAjS = Valor("862", anio, true) + Valor("863", anio, true);
                decimal benefAjS = Valor("048", anio, true) + Valor("1149", anio, true);

                decimal netoS = impCausadoAjS - retAjS - credAntAjS - credIsdAjS - benefAjS;
                decimal saldoFavorCalc = netoS < 0m ? Math.Abs(netoS) : 0m;
                decimal impPagarCalc = netoS > 0m ? netoS : 0m;

                matriz.ResumenPorAnio[anio] = new ResumenCalculoPeriodoRentaDto
                {
                    AnioFiscal = anio,
                    ImpuestoCausadoDeclarado = Valor("850", anio, false) + Valor("063", anio, false),
                    RetencionesDeclarado = Valor("857", anio, false) + Valor("859", anio, false),
                    CreditoAniosAntDeclarado = Valor("861", anio, false),
                    CreditoIsdDeclarado = Valor("862", anio, false) + Valor("863", anio, false),
                    SaldoFavorDeclarado = Valor("870", anio, false) > 0m ? Valor("870", anio, false) : Valor("866", anio, false),
                    ImpuestoCausadoAjustado = impCausadoAjS,
                    RetencionesAjustado = retAjS,
                    CreditoAniosAntAjustado = credAntAjS,
                    CreditoIsdAjustado = credIsdAjS,
                    SaldoFavorCalculado = saldoFavorCalc,
                    ImpuestoPagarCalculado = impPagarCalc
                };
            }
        }

        public static void GuardarAjustesAnalista(
            string origenTipo,
            int origenId,
            IEnumerable<AjusteAnalistaInputDto> ajustes,
            int usuarioId,
            string usuarioNombre)
        {
            if (ajustes == null) return;

            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null))
                    throw new InvalidOperationException("Falta ejecutar el script db/20261201_002_renta_analisis_documental.sql en SQL Server.");

                using (var tx = cn.BeginTransaction())
                {
                    foreach (var aj in ajustes)
                    {
                        decimal? valorDeclarado = null;
                        using (var cmdDec = new SqlCommand(@"
                            SELECT TOP (1) c.ValorDeclarado
                            FROM dbo.GTRentaCasilleroExtraido c
                            INNER JOIN dbo.GTRentaDeclaracionDocumento d ON d.Id = c.DocumentoId
                            WHERE d.OrigenTipo = @ot AND d.OrigenId = @oi AND d.AnioFiscal = @anio
                              AND d.EsActivo = 1 AND c.Casillero = @cas", cn, tx))
                        {
                            cmdDec.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                            cmdDec.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                            cmdDec.Parameters.Add("@anio", SqlDbType.Int).Value = aj.AnioFiscal;
                            cmdDec.Parameters.Add("@cas", SqlDbType.VarChar, 10).Value = aj.Casillero;
                            object res = cmdDec.ExecuteScalar();
                            if (res != null && res != DBNull.Value)
                                valorDeclarado = Convert.ToDecimal(res, CultureInfo.InvariantCulture);
                        }

                        decimal? valorAnterior = null;
                        bool existe = false;
                        using (var cmdPrev = new SqlCommand(@"
                            SELECT ValorAjustado FROM dbo.GTRentaAnalisisAjuste
                            WHERE OrigenTipo = @ot AND OrigenId = @oi AND AnioFiscal = @anio AND Casillero = @cas", cn, tx))
                        {
                            cmdPrev.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                            cmdPrev.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                            cmdPrev.Parameters.Add("@anio", SqlDbType.Int).Value = aj.AnioFiscal;
                            cmdPrev.Parameters.Add("@cas", SqlDbType.VarChar, 10).Value = aj.Casillero;
                            using (var rd = cmdPrev.ExecuteReader())
                            {
                                if (rd.Read())
                                {
                                    existe = true;
                                    valorAnterior = rd.IsDBNull(0) ? (decimal?)null : rd.GetDecimal(0);
                                }
                            }
                        }

                        string obs = (aj.Observacion ?? string.Empty).Trim();
                        if (obs.Length > 500) obs = obs.Substring(0, 500);

                        if (existe)
                        {
                            using (var cmdUpd = new SqlCommand(@"
                                UPDATE dbo.GTRentaAnalisisAjuste
                                SET ValorDeclaradoRef = @dec, ValorAjustado = @aj, Observacion = @obs,
                                    UsuarioModifica = @usr, UsuarioModificaNombre = @unom, FechaModificacion = SYSUTCDATETIME()
                                WHERE OrigenTipo = @ot AND OrigenId = @oi AND AnioFiscal = @anio AND Casillero = @cas", cn, tx))
                            {
                                ConfigurarParamsAjuste(cmdUpd, origenTipo, origenId, aj.AnioFiscal, aj.Casillero, valorDeclarado, aj.ValorAjustado, obs, usuarioId, usuarioNombre);
                                cmdUpd.ExecuteNonQuery();
                            }
                        }
                        else
                        {
                            using (var cmdIns = new SqlCommand(@"
                                INSERT INTO dbo.GTRentaAnalisisAjuste
                                (OrigenTipo, OrigenId, AnioFiscal, Casillero, ValorDeclaradoRef, ValorAjustado, Observacion, UsuarioModifica, UsuarioModificaNombre)
                                VALUES (@ot, @oi, @anio, @cas, @dec, @aj, @obs, @usr, @unom)", cn, tx))
                            {
                                ConfigurarParamsAjuste(cmdIns, origenTipo, origenId, aj.AnioFiscal, aj.Casillero, valorDeclarado, aj.ValorAjustado, obs, usuarioId, usuarioNombre);
                                cmdIns.ExecuteNonQuery();
                            }
                        }

                        if (valorAnterior != aj.ValorAjustado || !string.IsNullOrEmpty(obs))
                        {
                            RegistrarHistorial(cn, tx, origenTipo, origenId, aj.AnioFiscal, aj.Casillero,
                                "AJUSTE_ANALISTA", valorAnterior, aj.ValorAjustado, obs, usuarioId, usuarioNombre);
                        }
                    }
                    tx.Commit();
                }
            }
        }

        public static void RegistrarGeneracionPdf(string origenTipo, int origenId, int usuarioId, string usuarioNombre)
        {
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                if (!TablasExisten(cn, null)) return;
                RegistrarHistorial(cn, null, origenTipo, origenId, null, null,
                    "GENERACION_PDF", null, null, "Exportación PDF de análisis documental de Renta.", usuarioId, usuarioNombre);
            }
        }

        public static bool DocumentoPerteneceAOrigen(int documentoId, string origenTipo, int origenId)
        {
            if (documentoId <= 0 || origenId <= 0 || string.IsNullOrWhiteSpace(origenTipo)) return false;
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand(
                    "SELECT COUNT(*) FROM dbo.GTRentaDeclaracionDocumento WITH (NOLOCK) WHERE Id = @id AND OrigenTipo = @ot AND OrigenId = @oi", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = documentoId;
                    cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                    cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                    return Convert.ToInt32(cmd.ExecuteScalar(), CultureInfo.InvariantCulture) > 0;
                }
            }
        }

        public static byte[] ObtenerContenidoPdfDocumento(int documentoId, out string nombreArchivo)
        {
            nombreArchivo = "declaracion.pdf";
            using (var cn = new SqlConnection(CadenaConexion))
            {
                cn.Open();
                using (var cmd = new SqlCommand("SELECT NombreArchivo, Contenido FROM dbo.GTRentaDeclaracionDocumento WITH (NOLOCK) WHERE Id = @id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = documentoId;
                    using (var rd = cmd.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            nombreArchivo = rd.GetString(0);
                            return (byte[])rd[1];
                        }
                    }
                }
            }
            return null;
        }

        private static void ConfigurarParamsAjuste(SqlCommand cmd, string origenTipo, int origenId, int anio, string casillero,
            decimal? dec, decimal? aj, string obs, int usuarioId, string usuarioNombre)
        {
            cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
            cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
            cmd.Parameters.Add("@anio", SqlDbType.Int).Value = anio;
            cmd.Parameters.Add("@cas", SqlDbType.VarChar, 10).Value = casillero;
            var pDec = cmd.Parameters.Add("@dec", SqlDbType.Decimal);
            pDec.Precision = 18; pDec.Scale = 2; pDec.Value = (object)dec ?? DBNull.Value;
            var pAj = cmd.Parameters.Add("@aj", SqlDbType.Decimal);
            pAj.Precision = 18; pAj.Scale = 2; pAj.Value = (object)aj ?? DBNull.Value;
            cmd.Parameters.Add("@obs", SqlDbType.NVarChar, 500).Value = string.IsNullOrEmpty(obs) ? (object)DBNull.Value : obs;
            cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
            cmd.Parameters.Add("@unom", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
        }

        private static void RegistrarHistorial(SqlConnection cn, SqlTransaction tx, string origenTipo, int origenId,
            int? anio, string casillero, string accion, decimal? anterior, decimal? nuevo, string obs, int usuarioId, string usuarioNombre)
        {
            if (tx == null)
            {
                using (var check = new SqlCommand("SELECT CASE WHEN OBJECT_ID(N'dbo.GTRentaAnalisisHistorial', N'U') IS NOT NULL THEN 1 ELSE 0 END", cn))
                    if (Convert.ToInt32(check.ExecuteScalar()) == 0) return;
            }
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID(N'dbo.GTRentaAnalisisHistorial', N'U') IS NOT NULL
                BEGIN
                    INSERT INTO dbo.GTRentaAnalisisHistorial
                    (OrigenTipo, OrigenId, AnioFiscal, Casillero, Accion, ValorAnterior, ValorNuevo, Observacion, UsuarioId, UsuarioNombre)
                    VALUES (@ot, @oi, @anio, @cas, @acc, @ant, @nvo, @obs, @usr, @unom);
                END", cn, tx))
            {
                cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                cmd.Parameters.Add("@anio", SqlDbType.Int).Value = (object)anio ?? DBNull.Value;
                cmd.Parameters.Add("@cas", SqlDbType.VarChar, 10).Value = (object)casillero ?? DBNull.Value;
                cmd.Parameters.Add("@acc", SqlDbType.VarChar, 40).Value = accion;
                var pAnt = cmd.Parameters.Add("@ant", SqlDbType.Decimal);
                pAnt.Precision = 18; pAnt.Scale = 2; pAnt.Value = (object)anterior ?? DBNull.Value;
                var pNvo = cmd.Parameters.Add("@nvo", SqlDbType.Decimal);
                pNvo.Precision = 18; pNvo.Scale = 2; pNvo.Value = (object)nuevo ?? DBNull.Value;
                cmd.Parameters.Add("@obs", SqlDbType.NVarChar, 500).Value = (object)obs ?? DBNull.Value;
                cmd.Parameters.Add("@usr", SqlDbType.Int).Value = usuarioId;
                cmd.Parameters.Add("@unom", SqlDbType.NVarChar, 150).Value = (object)usuarioNombre ?? DBNull.Value;
                cmd.ExecuteNonQuery();
            }
        }

        internal static List<VersionDocumentoRentaDto> ObtenerVersionesDocumentos(string origenTipo, int origenId)
        {
            var lista = new List<VersionDocumentoRentaDto>();
            if (origenId <= 0) return lista;

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID(N'dbo.GTRentaDeclaracionDocumento', N'U') IS NOT NULL
                BEGIN
                    SELECT Id, AnioFiscal, NombreArchivo, ISNULL(TipoDeclaracion,'') AS TipoDeclaracion,
                           ISNULL(NumeroSerial,'') AS NumeroSerial, OrigenLectura, EstadoValidacion, EsActivo, FechaCarga
                    FROM dbo.GTRentaDeclaracionDocumento
                    WHERE OrigenTipo = @ot AND OrigenId = @oi
                    ORDER BY AnioFiscal ASC, Id DESC;
                END", cn))
            {
                cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        lista.Add(new VersionDocumentoRentaDto
                        {
                            Id = rd.GetInt32(0),
                            AnioFiscal = rd.GetInt32(1),
                            NombreArchivo = rd.GetString(2),
                            TipoDeclaracion = rd.GetString(3),
                            NumeroSerial = rd.GetString(4),
                            OrigenLectura = rd.GetString(5),
                            EstadoValidacion = rd.GetString(6),
                            EsActivo = rd.GetBoolean(7),
                            FechaCarga = rd.GetDateTime(8)
                        });
                    }
                }
            }
            return lista;
        }

        internal static List<HistorialAnalisisRentaDto> ObtenerHistorialAnalisis(string origenTipo, int origenId)
        {
            var lista = new List<HistorialAnalisisRentaDto>();
            if (origenId <= 0) return lista;

            using (var cn = new SqlConnection(CadenaConexion))
            using (var cmd = new SqlCommand(@"
                IF OBJECT_ID(N'dbo.GTRentaAnalisisHistorial', N'U') IS NOT NULL
                BEGIN
                    SELECT TOP (40) Id, AnioFiscal, Casillero, Accion, ValorAnterior, ValorNuevo, Observacion, UsuarioNombre, Fecha
                    FROM dbo.GTRentaAnalisisHistorial
                    WHERE OrigenTipo = @ot AND OrigenId = @oi
                    ORDER BY Id DESC;
                END", cn))
            {
                cmd.Parameters.Add("@ot", SqlDbType.VarChar, 20).Value = origenTipo;
                cmd.Parameters.Add("@oi", SqlDbType.Int).Value = origenId;
                cn.Open();
                using (var rd = cmd.ExecuteReader())
                {
                    while (rd.Read())
                    {
                        lista.Add(new HistorialAnalisisRentaDto
                        {
                            Id = rd.GetInt32(0),
                            AnioFiscal = rd.IsDBNull(1) ? (int?)null : rd.GetInt32(1),
                            Casillero = rd.IsDBNull(2) ? string.Empty : rd.GetString(2),
                            Accion = rd.GetString(3),
                            ValorAnterior = rd.IsDBNull(4) ? (decimal?)null : rd.GetDecimal(4),
                            ValorNuevo = rd.IsDBNull(5) ? (decimal?)null : rd.GetDecimal(5),
                            Observacion = rd.IsDBNull(6) ? string.Empty : rd.GetString(6),
                            UsuarioNombre = rd.IsDBNull(7) ? string.Empty : rd.GetString(7),
                            Fecha = rd.GetDateTime(8)
                        });
                    }
                }
            }
            return lista;
        }
    }

    public sealed class VersionDocumentoRentaDto
    {
        public int Id { get; set; }
        public int AnioFiscal { get; set; }
        public string NombreArchivo { get; set; }
        public string TipoDeclaracion { get; set; }
        public string NumeroSerial { get; set; }
        public string OrigenLectura { get; set; }
        public string EstadoValidacion { get; set; }
        public bool EsActivo { get; set; }
        public DateTime FechaCarga { get; set; }
    }

    public sealed class HistorialAnalisisRentaDto
    {
        public int Id { get; set; }
        public int? AnioFiscal { get; set; }
        public string Casillero { get; set; }
        public string Accion { get; set; }
        public decimal? ValorAnterior { get; set; }
        public decimal? ValorNuevo { get; set; }
        public string Observacion { get; set; }
        public string UsuarioNombre { get; set; }
        public DateTime Fecha { get; set; }
    }
}
