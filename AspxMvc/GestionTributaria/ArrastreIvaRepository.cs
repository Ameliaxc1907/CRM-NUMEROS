using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Linq;
using System.Web.Hosting;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaRepository
    {
        internal const int ServicioIvaNaturales = 67;

        private static bool EsquemaFuentesDisponible(Datos.DB_9AE444_facturacionAvEntities db)
        {
            return db.Database.SqlQuery<int>(@"
SELECT CASE WHEN COL_LENGTH('dbo.GTArrastreIvaComprobante','ValorRetenidoPdf') IS NOT NULL
 AND COL_LENGTH('dbo.GTArrastreIvaConciliacion','HashFuentes') IS NOT NULL
 AND COL_LENGTH('dbo.GTArrastreIvaPeriodo','DetalleCasillasJson') IS NOT NULL
 AND COL_LENGTH('dbo.GTArrastreIvaPeriodo','SaldoInicialManual') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
        }

        private static void ExigirEsquemaFuentes(Datos.DB_9AE444_facturacionAvEntities db)
        {
            if (!EsquemaFuentesDisponible(db))
                throw new InvalidOperationException("La base requiere la actualización de análisis de arrastre (db/20261111_001_arrastre_fuentes_validaciones.sql) antes de guardar cambios.");
        }

        internal static bool EsServicioIvaNaturales(int servicioId, string descripcion)
        {
            string nombre = OrdenesDevolucionesService.Normalizar(descripcion);
            if (nombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA EMPRESAS" || nombre == "RECLAMO DE IVA EMPRESAS")
                return false;

            return servicioId > 0 && (servicioId == ServicioIvaNaturales
                || nombre == "DEVOLUCION DE RETENCION EN LA FUENTE DE IVA NATURALES"
                || nombre == "RECLAMO DE IVA NATURALES");
        }

        internal static bool ClienteObligadoContabilidad(Datos.CLIENTES cliente)
        {
            if (cliente == null) return false;
            string obligacion = (cliente.oblgConta ?? string.Empty).Trim();
            return cliente.Contabilidad == 1 || obligacion.StartsWith("S", StringComparison.OrdinalIgnoreCase)
                || obligacion.Equals("OBLIGADO", StringComparison.OrdinalIgnoreCase);
        }

        public static bool? ObtenerObligacionContable(int ventaId)
        {
            if (ventaId <= 0) return null;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                return ObtenerObligacionContable(db, ventaId);
            }
        }

        public static int ObtenerVentaIdDeOrden(int ordenId)
        {
            if (ordenId <= 0) return 0;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    return db.Database.SqlQuery<int>(@"
SELECT TOP (1) VentaId FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK)
WHERE Id = @ordenId", new SqlParameter("@ordenId", ordenId)).FirstOrDefault();
                }
                catch
                {
                    return 0;
                }
            }
        }

        public static Datos.CLIENTES ObtenerClienteDeVenta(int ventaId)
        {
            if (ventaId <= 0) return null;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    var venta = db.GTCLIENTESSERVICIOS.FirstOrDefault(v => v.sec == ventaId);
                    if (venta == null || !venta.idCliente.HasValue) return null;
                    return db.CLIENTES.FirstOrDefault(c => c.codCliente == venta.idCliente.Value);
                }
                catch
                {
                    return null;
                }
            }
        }

        public static Datos.CLIENTES ObtenerClienteDeOrden(int ordenId)
        {
            int vId = ObtenerVentaIdDeOrden(ordenId);
            return ObtenerClienteDeVenta(vId);
        }

        public static int ObtenerServicioIdDeVenta(int ventaId)
        {
            if (ventaId <= 0) return 0;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                try
                {
                    return db.Database.SqlQuery<int>(@"
SELECT TOP (1) idServicio FROM dbo.GTCLIENTESSERVICIOS WITH (NOLOCK)
WHERE sec = @ventaId", new SqlParameter("@ventaId", ventaId)).FirstOrDefault();
                }
                catch
                {
                    return 0;
                }
            }
        }

        public static bool? ObtenerObligacionContable(Datos.DB_9AE444_facturacionAvEntities db, int ventaId)
        {
            if (db == null || ventaId <= 0) return null;
            try
            {
                return db.Database.SqlQuery<bool?>(@"
IF COL_LENGTH(N'dbo.GTCLIENTESSERVICIOS', N'ObligadoContabilidadIva') IS NOT NULL
    EXEC sys.sp_executesql N'SELECT ObligadoContabilidadIva FROM dbo.GTCLIENTESSERVICIOS WHERE sec = @venta;',
        N'@venta int', @venta = @id;
ELSE
    SELECT CAST(NULL AS bit);", new SqlParameter("@id", ventaId)).SingleOrDefault();
            }
            catch
            {
                return null;
            }
        }

        internal static void GuardarObligacionContable(Datos.DB_9AE444_facturacionAvEntities db, int ventaId, int servicioId, bool obligado)
        {
            try
            {
                int filas = db.Database.ExecuteSqlCommand(@"
UPDATE dbo.GTCLIENTESSERVICIOS
SET ObligadoContabilidadIva = @obligado
WHERE sec = @venta AND idServicio = @servicio
    AND ISNULL(estadoEliminado, 'NO') <> 'SI' AND ISNULL(estado, '') NOT IN ('COTIZACION', 'ELIMINADO');",
                    new SqlParameter("@obligado", obligado), new SqlParameter("@venta", ventaId),
                    new SqlParameter("@servicio", servicioId));
                if (filas == 0)
                    throw new InvalidOperationException("La venta de devolución de IVA Naturales no está disponible para guardar la obligación contable.");
            }
            catch (SqlException ex) when (ex.Number == 207)
            {
                throw new InvalidOperationException("Aplique el script 20261110_001_obligacion_contable_iva_naturales.sql para guardar la obligación contable.", ex);
            }
        }

        // Almacén seguro en memoria para simulación y fallback de períodos y conciliaciones no relacionales
        private static readonly ConcurrentDictionary<int, List<ArrastrePeriodoDto>> CachePeriodosPorOrden =
            new ConcurrentDictionary<int, List<ArrastrePeriodoDto>>();

        private static readonly ConcurrentDictionary<int, List<ArrastreCuentaMayorDto>> CacheMayoresPorOrden =
            new ConcurrentDictionary<int, List<ArrastreCuentaMayorDto>>();

        private static readonly ConcurrentDictionary<int, List<ArrastreMayorMovimientoClasificadoDto>> CacheMovimientosMayorPorOrden =
            new ConcurrentDictionary<int, List<ArrastreMayorMovimientoClasificadoDto>>();

        public static bool TablaMovimientosMayorDisponibleEnBd()
        {
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    return db.Database.SqlQuery<int>(
                        "SELECT CASE WHEN OBJECT_ID('dbo.GTArrastreIvaMayorMovimiento', 'U') IS NOT NULL THEN 1 ELSE 0 END")
                        .FirstOrDefault() == 1;
                }
            }
            catch
            {
                return false;
            }
        }



        public static bool TablasDisponiblesEnBd()
        {
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    int count = db.Database.SqlQuery<int>(@"
                        SELECT COUNT(*) FROM sys.tables 
                        WHERE name IN ('GTArrastreIvaPeriodo', 'GTArrastreIvaComprobante', 'GTArrastreIvaMovimientoComprobante', 'GTArrastreIvaMayor')").FirstOrDefault();
                    return count >= 3;
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool EsServicioAutorizado(int servicioId)
        {
            return servicioId == 66 || servicioId == 67;
        }

        public List<ArrastrePeriodoDto> ObtenerPeriodos(int ordenId)
        {
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var lista = db.Database.SqlQuery<ArrastrePeriodoDto>(@"
                            SELECT * FROM dbo.GTArrastreIvaPeriodo WITH (NOLOCK)
                            WHERE OrdenId = @ordenId AND EsVersionVigente = 1
                            ORDER BY Anio, Mes",
                            new SqlParameter("@ordenId", ordenId)).ToList();
                        if (lista.Count > 0)
                        {
                            foreach (var p in lista)
                            {
                                if (string.IsNullOrEmpty(p.ArchivoOrigen) && !string.IsNullOrEmpty(p.ObservacionesAuditoria))
                                {
                                    var mArc = System.Text.RegularExpressions.Regex.Match(p.ObservacionesAuditoria, @"\[Archivo:\s*([^\]]+)\]");
                                    if (mArc.Success) p.ArchivoOrigen = mArc.Groups[1].Value.Trim();
                                }
                            }
                            CachePeriodosPorOrden[ordenId] = new List<ArrastrePeriodoDto>(lista);
                            return lista;
                        }
                        if (!CachePeriodosPorOrden.ContainsKey(ordenId))
                            return lista;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura BD GTArrastreIvaPeriodo: {0}", ex.Message);
                }
            }

            List<ArrastrePeriodoDto> cached;
            if (CachePeriodosPorOrden.TryGetValue(ordenId, out cached))
                return cached;

            return new List<ArrastrePeriodoDto>();
        }

        public List<ArrastrePeriodoDto> ObtenerHistorialPeriodos104(int ordenId)
        {
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var lista = db.Database.SqlQuery<ArrastrePeriodoDto>(@"
                            SELECT * FROM dbo.GTArrastreIvaPeriodo WITH (NOLOCK)
                            WHERE OrdenId = @ordenId
                            ORDER BY Anio, Mes, NumeroVersion",
                            new SqlParameter("@ordenId", ordenId)).ToList();
                        return lista;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura historial BD GTArrastreIvaPeriodo: {0}", ex.Message);
                }
            }
            return ObtenerPeriodos(ordenId);
        }

        public static bool Declaraciones104SonIdenticas(ArrastrePeriodoDto a, ArrastrePeriodoDto b)
        {
            if (a == null || b == null) return false;
            string tA = string.IsNullOrWhiteSpace(a.TipoDeclaracion) ? "ORIGINAL" : a.TipoDeclaracion.Trim().ToUpperInvariant();
            string tB = string.IsNullOrWhiteSpace(b.TipoDeclaracion) ? "ORIGINAL" : b.TipoDeclaracion.Trim().ToUpperInvariant();
            if (!string.Equals(tA, tB, StringComparison.OrdinalIgnoreCase)) return false;

            string fA = (a.NumeroFormularioSRI ?? "").Trim();
            string fB = (b.NumeroFormularioSRI ?? "").Trim();
            if (string.Equals(fA, "Declarado", StringComparison.OrdinalIgnoreCase)) fA = "";
            if (string.Equals(fB, "Declarado", StringComparison.OrdinalIgnoreCase)) fB = "";
            if (!string.IsNullOrEmpty(fA) && !string.IsNullOrEmpty(fB) && !string.Equals(fA, fB, StringComparison.OrdinalIgnoreCase))
                return false;

            return Math.Abs(a.Dec411 - b.Dec411) <= 0.005m &&
                   Math.Abs(a.Dec419 - b.Dec419) <= 0.005m &&
                   Math.Abs(a.Dec482 - b.Dec482) <= 0.005m &&
                   Math.Abs(a.Dec499 - b.Dec499) <= 0.005m &&
                   Math.Abs(a.Dec510 - b.Dec510) <= 0.005m &&
                   Math.Abs(a.Dec519 - b.Dec519) <= 0.005m &&
                   Math.Abs(a.Dec563 - b.Dec563) <= 0.0005m &&
                   Math.Abs(a.Dec564 - b.Dec564) <= 0.005m &&
                   Math.Abs(a.Dec601 - b.Dec601) <= 0.005m &&
                   Math.Abs(a.Dec602 - b.Dec602) <= 0.005m &&
                   Math.Abs(a.Dec605 - b.Dec605) <= 0.005m &&
                   Math.Abs(a.Dec606 - b.Dec606) <= 0.005m &&
                   Math.Abs(a.Dec609 - b.Dec609) <= 0.005m &&
                   Math.Abs(a.Dec613 - b.Dec613) <= 0.005m &&
                   Math.Abs(a.Dec615 - b.Dec615) <= 0.005m &&
                   Math.Abs(a.Dec617 - b.Dec617) <= 0.005m &&
                   Math.Abs(a.Dec620 - b.Dec620) <= 0.005m;
        }

        /// <summary>
        /// Incorpora declaraciones Formulario 104 de forma acumulativa y no destructiva.
        /// Nunca elimina períodos previos, omite duplicados idénticos, archiva la Original como histórica (EsVersionVigente=0)
        /// cuando ingresa una Sustitutiva válida, y protege los existentes frente a conflictos sin sobrescribirlos.
        /// </summary>
        public Arrastre104IncorporacionResultadoDto IncorporarDeclaraciones104(int ordenId, List<ArrastrePeriodoDto> candidatas, int usuarioId)
        {
            var res = new Arrastre104IncorporacionResultadoDto();
            if (candidatas == null || candidatas.Count == 0)
            {
                res.PeriodosVigentes = ObtenerPeriodos(ordenId) ?? new List<ArrastrePeriodoDto>();
                return res;
            }
            if (usuarioId <= 0) usuarioId = 54;

            var vigentes = ObtenerPeriodos(ordenId) ?? new List<ArrastrePeriodoDto>();
            var nuevasParaInsertar = new List<ArrastrePeriodoDto>();
            var sustituciones = new List<Tuple<ArrastrePeriodoDto, ArrastrePeriodoDto>>(); // (anteriorOriginal, nuevaSustitutiva)

            foreach (var cand in candidatas)
            {
                if (cand == null || !cand.TienePeriodoIdentificable) continue;

                cand.OrdenId = ordenId;
                cand.UsuarioModifica = usuarioId;
                cand.FechaModificacion = DateTime.Now;
                if (string.IsNullOrWhiteSpace(cand.TipoDeclaracion)) cand.TipoDeclaracion = "ORIGINAL";
                cand.EsVersionVigente = true;
                if (cand.EsPeriodicidadSemestral)
                {
                    cand.Mes = cand.Semestre == 2 ? 7 : 1;
                    cand.MesInicio = (byte)cand.MesInicioCobertura;
                    cand.MesFin = (byte)cand.MesFinCobertura;
                }
                else
                {
                    cand.Semestre = 0;
                    cand.MesInicio = (byte)cand.Mes;
                    cand.MesFin = (byte)cand.Mes;
                }

                string etiqPeriodo = cand.EsPeriodicidadSemestral
                    ? cand.NombrePeriodo
                    : string.Format("{0:D2}/{1}", cand.Mes, cand.Anio);

                var ex = vigentes.FirstOrDefault(v => v.EsMismoPeriodoDeclaracion(cand));
                if (ex == null)
                {
                    cand.NumeroVersion = 1;
                    nuevasParaInsertar.Add(cand);
                    vigentes.Add(cand);
                    res.Nuevos++;
                    res.MensajesDetalle.Add(string.Format("{0}: incorporado ({1} {2} Form. {3}).",
                        etiqPeriodo, cand.Periodicidad, cand.TipoDeclaracion, cand.NumeroFormularioSRI ?? "S/N"));
                    continue;
                }

                if (Declaraciones104SonIdenticas(ex, cand))
                {
                    res.OmitidosDuplicados++;
                    res.MensajesDetalle.Add(string.Format("{0}: omitido por duplicidad exacta (ya incorporado en '{1}').",
                        etiqPeriodo, ex.ArchivoOrigen ?? "registro previo"));
                    continue;
                }

                string tipoEx = (ex.TipoDeclaracion ?? "ORIGINAL").Trim().ToUpperInvariant();
                string tipoCand = (cand.TipoDeclaracion ?? "ORIGINAL").Trim().ToUpperInvariant();
                if (tipoCand == "SUSTITUTIVA" && tipoEx == "ORIGINAL")
                {
                    cand.NumeroFormularioSustituye = !string.IsNullOrWhiteSpace(cand.NumeroFormularioSustituye)
                        ? cand.NumeroFormularioSustituye
                        : ex.NumeroFormularioSRI;
                    if (string.IsNullOrWhiteSpace(cand.ObservacionesAuditoria) || !cand.ObservacionesAuditoria.Contains("SUSTITUTIVA VIGENTE"))
                    {
                        cand.ObservacionesAuditoria = string.Format(
                            "[SUSTITUTIVA VIGENTE] Sustituye a Original Form. {0} ({1}). Archivo: {2}. {3}",
                            ex.NumeroFormularioSRI ?? "S/N",
                            ex.ArchivoOrigen ?? "previo",
                            cand.ArchivoOrigen ?? "",
                            cand.ObservacionesAuditoria ?? "").Trim();
                    }
                    sustituciones.Add(Tuple.Create(ex, cand));
                    vigentes.Remove(ex);
                    vigentes.Add(cand);
                    res.SustitucionesVigentes++;
                    res.MensajesDetalle.Add(string.Format("{0}: sustitutiva vigente (Form. {1}) reemplaza original (Form. {2}) conservando trazabilidad.",
                        etiqPeriodo, cand.NumeroFormularioSRI ?? "S/N", ex.NumeroFormularioSRI ?? "S/N"));
                    continue;
                }

                // Conflicto no resuelto: conservar el existente vigente sin sobrescribir silenciosamente
                res.ConflictosNoResueltos++;
                string msgConf = string.Format(
                    "{0}: ya existe {1} (Form. {2}, archivo '{3}', 609=${4:N2}) y el nuevo documento '{5}' ({6} Form. {7}, 609=${8:N2}) presenta diferencias. Se conserva el vigente sin sobrescribir.",
                    etiqPeriodo, tipoEx, ex.NumeroFormularioSRI ?? "S/N", ex.ArchivoOrigen ?? "BD", ex.Dec609,
                    cand.ArchivoOrigen ?? "nuevo", tipoCand, cand.NumeroFormularioSRI ?? "S/N", cand.Dec609);
                res.MensajesConflicto.Add(msgConf);
                res.MensajesDetalle.Add(msgConf);
            }

            vigentes = vigentes.OrderBy(p => p.Anio).ThenBy(p => p.MesInicioCobertura).ThenBy(p => p.EsPeriodicidadSemestral ? 1 : 0).ToList();
            for (int i = 0; i < vigentes.Count; i++)
                vigentes[i].NumeroPeriodoSecuencia = i + 1;

            if ((nuevasParaInsertar.Count > 0 || sustituciones.Count > 0) && TablasDisponiblesEnBd())
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    bool tieneColumnasExt = false;
                    bool tieneColumnasPeriodicidad = false;
                    try
                    {
                        tieneColumnasExt = db.Database.SqlQuery<int>(@"
                            SELECT CASE WHEN COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'ArchivoOrigen') IS NOT NULL 
                                         AND COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'DetalleCasillasJson') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
                        tieneColumnasPeriodicidad = db.Database.SqlQuery<int>(@"
                            SELECT CASE WHEN COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'Periodicidad') IS NOT NULL
                                         AND COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'Semestre') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
                    }
                    catch { }

                    bool haySemestralesNuevas = nuevasParaInsertar.Any(x => x.EsPeriodicidadSemestral)
                        || sustituciones.Any(x => x.Item2.EsPeriodicidadSemestral);
                    if (haySemestralesNuevas && !tieneColumnasPeriodicidad)
                    {
                        throw new InvalidOperationException(
                            "La base de datos requiere aplicar el script db/20261230_001_arrastre_periodicidad_semestral.sql antes de persistir declaraciones semestrales (no se almacenan como mensuales artificiales).");
                    }

                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            // 1. Archivar originales reemplazadas por sustitutiva (EsVersionVigente = 0) antes de insertar la sustitutiva vigente
                            foreach (var sup in sustituciones)
                            {
                                var orig = sup.Item1;
                                var sust = sup.Item2;
                                string notaArch = string.Format(" | [HISTORICO SUSTITUIDO por Form. {0}]", sust.NumeroFormularioSRI ?? "S/N");
                                if (tieneColumnasPeriodicidad)
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        SET QUOTED_IDENTIFIER ON;
                                        SET ANSI_NULLS ON;
                                        UPDATE dbo.GTArrastreIvaPeriodo
                                        SET EsVersionVigente = 0,
                                            ObservacionesAuditoria = LEFT(ISNULL(ObservacionesAuditoria, '') + @nota, 1000),
                                            UsuarioModifica = @usr,
                                            FechaModificacion = GETDATE()
                                        WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes
                                          AND Periodicidad = @per AND Semestre = @sem AND EsVersionVigente = 1;",
                                        new SqlParameter("@nota", notaArch),
                                        new SqlParameter("@usr", usuarioId),
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", orig.Anio),
                                        new SqlParameter("@mes", orig.Mes),
                                        new SqlParameter("@per", orig.Periodicidad),
                                        new SqlParameter("@sem", orig.Semestre));

                                    int maxVerPer = db.Database.SqlQuery<int>(@"
                                        SELECT ISNULL(MAX(NumeroVersion), 0) FROM dbo.GTArrastreIvaPeriodo
                                        WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes
                                          AND Periodicidad = @per AND Semestre = @sem",
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", sust.Anio),
                                        new SqlParameter("@mes", sust.Mes),
                                        new SqlParameter("@per", sust.Periodicidad),
                                        new SqlParameter("@sem", sust.Semestre)).Single();
                                    sust.NumeroVersion = maxVerPer + 1;
                                }
                                else
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        SET QUOTED_IDENTIFIER ON;
                                        SET ANSI_NULLS ON;
                                        UPDATE dbo.GTArrastreIvaPeriodo
                                        SET EsVersionVigente = 0,
                                            ObservacionesAuditoria = LEFT(ISNULL(ObservacionesAuditoria, '') + @nota, 1000),
                                            UsuarioModifica = @usr,
                                            FechaModificacion = GETDATE()
                                        WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND EsVersionVigente = 1;",
                                        new SqlParameter("@nota", notaArch),
                                        new SqlParameter("@usr", usuarioId),
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", orig.Anio),
                                        new SqlParameter("@mes", orig.Mes));

                                    int maxVer = db.Database.SqlQuery<int>(@"
                                        SELECT ISNULL(MAX(NumeroVersion), 0) FROM dbo.GTArrastreIvaPeriodo
                                        WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes",
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", sust.Anio),
                                        new SqlParameter("@mes", sust.Mes)).Single();
                                    sust.NumeroVersion = maxVer + 1;
                                }
                                nuevasParaInsertar.Add(sust);
                            }

                            // 2. Insertar nuevas declaraciones (períodos nuevos y sustitutivas con su nuevo NumeroVersion)
                            foreach (var p in nuevasParaInsertar)
                            {
                                string obsConArchivo = p.ObservacionesAuditoria ?? string.Empty;
                                if (!string.IsNullOrEmpty(p.ArchivoOrigen) && !obsConArchivo.Contains("[Archivo:"))
                                    obsConArchivo = string.Format("[Archivo: {0}] {1}", p.ArchivoOrigen, obsConArchivo).Trim();

                                if (tieneColumnasExt && tieneColumnasPeriodicidad)
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        SET QUOTED_IDENTIFIER ON;
                                        SET ANSI_NULLS ON;
                                        INSERT INTO dbo.GTArrastreIvaPeriodo (
                                            OrdenId, Anio, Mes, Periodicidad, Semestre, MesInicio, MesFin,
                                            NumeroPeriodoSecuencia, NumeroVersion, EsVersionVigente,
                                            TipoDeclaracion, NumeroFormularioSRI, NumeroFormularioSustituye,
                                            Dec411, Dec419, Dec482, Dec499, Dec510, Dec519, Dec563, Dec564,
                                            Dec601, Dec602, Dec605, Dec606, Dec609, Dec613, Dec615, Dec617, Dec620,
                                            BaseDebitoAjustado, BaseCreditoAjustado, ImpuestoCausadoAjustado, CreditoMesAjustado,
                                            SaldoProxAdquisicionesAjustado, SaldoProxRetencionesAjustado, SubtotalPagarAjustado,
                                            DetalleCasillasJson, RucContribuyente, RazonSocialContribuyente, ArchivoOrigen,
                                            ObservacionesAuditoria, UsuarioModifica
                                        ) VALUES (
                                            @ordenId, @anio, @mes, @per, @sem, @mesIni, @mesFin,
                                            @sec, @ver, 1,
                                            ISNULL(@tipoDec, 'ORIGINAL'), @numForm, @numSust,
                                            @dec411, @dec419, @dec482, @dec499, @dec510, @dec519, @dec563, @dec564,
                                            @dec601, @dec602, @dec605, @dec606, @dec609, @dec613, @dec615, @dec617, @dec620,
                                            @baseDeb, @baseCred, @impCaus, @credMes,
                                            @saldoAdq, @saldoRet, @subPagar,
                                            @casillas, @ruc104, @razon104, @archivo104, @obs, @usr
                                        );",
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", p.Anio),
                                        new SqlParameter("@mes", p.Mes),
                                        new SqlParameter("@per", p.Periodicidad),
                                        new SqlParameter("@sem", p.Semestre),
                                        new SqlParameter("@mesIni", p.MesInicioCobertura),
                                        new SqlParameter("@mesFin", p.MesFinCobertura),
                                        new SqlParameter("@sec", p.NumeroPeriodoSecuencia),
                                        new SqlParameter("@ver", p.NumeroVersion > 0 ? p.NumeroVersion : 1),
                                        new SqlParameter("@tipoDec", (object)p.TipoDeclaracion ?? "ORIGINAL"),
                                        new SqlParameter("@numForm", (object)p.NumeroFormularioSRI ?? DBNull.Value),
                                        new SqlParameter("@numSust", (object)p.NumeroFormularioSustituye ?? DBNull.Value),
                                        new SqlParameter("@dec411", p.Dec411), new SqlParameter("@dec419", p.Dec419),
                                        new SqlParameter("@dec482", p.Dec482), new SqlParameter("@dec499", p.Dec499),
                                        new SqlParameter("@dec510", p.Dec510), new SqlParameter("@dec519", p.Dec519),
                                        new SqlParameter("@dec563", p.Dec563 > 0 ? p.Dec563 : 1.0000m), new SqlParameter("@dec564", p.Dec564),
                                        new SqlParameter("@dec601", p.Dec601), new SqlParameter("@dec602", p.Dec602),
                                        new SqlParameter("@dec605", p.Dec605), new SqlParameter("@dec606", p.Dec606),
                                        new SqlParameter("@dec609", p.Dec609), new SqlParameter("@dec613", p.Dec613),
                                        new SqlParameter("@dec615", p.Dec615), new SqlParameter("@dec617", p.Dec617),
                                        new SqlParameter("@dec620", p.Dec620),
                                        new SqlParameter("@baseDeb", p.BaseDebitoAjustado), new SqlParameter("@baseCred", p.BaseCreditoAjustado),
                                        new SqlParameter("@impCaus", p.ImpuestoCausadoAjustado), new SqlParameter("@credMes", p.CreditoMesAjustado),
                                        new SqlParameter("@saldoAdq", p.SaldoProxAdquisicionesAjustado), new SqlParameter("@saldoRet", p.SaldoProxRetencionesAjustado),
                                        new SqlParameter("@subPagar", p.SubtotalPagarAjustado),
                                        new SqlParameter("@casillas", (object)p.DetalleCasillasJson ?? DBNull.Value),
                                        new SqlParameter("@ruc104", (object)p.RucContribuyente ?? DBNull.Value),
                                        new SqlParameter("@razon104", (object)p.RazonSocialContribuyente ?? DBNull.Value),
                                        new SqlParameter("@archivo104", (object)p.ArchivoOrigen ?? DBNull.Value),
                                        new SqlParameter("@obs", (object)obsConArchivo ?? DBNull.Value),
                                        new SqlParameter("@usr", usuarioId));
                                }
                                else if (tieneColumnasExt)
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        SET QUOTED_IDENTIFIER ON;
                                        SET ANSI_NULLS ON;
                                        INSERT INTO dbo.GTArrastreIvaPeriodo (
                                            OrdenId, Anio, Mes, NumeroPeriodoSecuencia, NumeroVersion, EsVersionVigente,
                                            TipoDeclaracion, NumeroFormularioSRI, NumeroFormularioSustituye,
                                            Dec411, Dec419, Dec482, Dec499, Dec510, Dec519, Dec563, Dec564,
                                            Dec601, Dec602, Dec605, Dec606, Dec609, Dec613, Dec615, Dec617, Dec620,
                                            BaseDebitoAjustado, BaseCreditoAjustado, ImpuestoCausadoAjustado, CreditoMesAjustado,
                                            SaldoProxAdquisicionesAjustado, SaldoProxRetencionesAjustado, SubtotalPagarAjustado,
                                            DetalleCasillasJson, RucContribuyente, RazonSocialContribuyente, ArchivoOrigen,
                                            ObservacionesAuditoria, UsuarioModifica
                                        ) VALUES (
                                            @ordenId, @anio, @mes, @sec, @ver, 1,
                                            ISNULL(@tipoDec, 'ORIGINAL'), @numForm, @numSust,
                                            @dec411, @dec419, @dec482, @dec499, @dec510, @dec519, @dec563, @dec564,
                                            @dec601, @dec602, @dec605, @dec606, @dec609, @dec613, @dec615, @dec617, @dec620,
                                            @baseDeb, @baseCred, @impCaus, @credMes,
                                            @saldoAdq, @saldoRet, @subPagar,
                                            @casillas, @ruc104, @razon104, @archivo104, @obs, @usr
                                        );",
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", p.Anio),
                                        new SqlParameter("@mes", p.Mes),
                                        new SqlParameter("@sec", p.NumeroPeriodoSecuencia),
                                        new SqlParameter("@ver", p.NumeroVersion > 0 ? p.NumeroVersion : 1),
                                        new SqlParameter("@tipoDec", (object)p.TipoDeclaracion ?? "ORIGINAL"),
                                        new SqlParameter("@numForm", (object)p.NumeroFormularioSRI ?? DBNull.Value),
                                        new SqlParameter("@numSust", (object)p.NumeroFormularioSustituye ?? DBNull.Value),
                                        new SqlParameter("@dec411", p.Dec411), new SqlParameter("@dec419", p.Dec419),
                                        new SqlParameter("@dec482", p.Dec482), new SqlParameter("@dec499", p.Dec499),
                                        new SqlParameter("@dec510", p.Dec510), new SqlParameter("@dec519", p.Dec519),
                                        new SqlParameter("@dec563", p.Dec563 > 0 ? p.Dec563 : 1.0000m), new SqlParameter("@dec564", p.Dec564),
                                        new SqlParameter("@dec601", p.Dec601), new SqlParameter("@dec602", p.Dec602),
                                        new SqlParameter("@dec605", p.Dec605), new SqlParameter("@dec606", p.Dec606),
                                        new SqlParameter("@dec609", p.Dec609), new SqlParameter("@dec613", p.Dec613),
                                        new SqlParameter("@dec615", p.Dec615), new SqlParameter("@dec617", p.Dec617),
                                        new SqlParameter("@dec620", p.Dec620),
                                        new SqlParameter("@baseDeb", p.BaseDebitoAjustado), new SqlParameter("@baseCred", p.BaseCreditoAjustado),
                                        new SqlParameter("@impCaus", p.ImpuestoCausadoAjustado), new SqlParameter("@credMes", p.CreditoMesAjustado),
                                        new SqlParameter("@saldoAdq", p.SaldoProxAdquisicionesAjustado), new SqlParameter("@saldoRet", p.SaldoProxRetencionesAjustado),
                                        new SqlParameter("@subPagar", p.SubtotalPagarAjustado),
                                        new SqlParameter("@casillas", (object)p.DetalleCasillasJson ?? DBNull.Value),
                                        new SqlParameter("@ruc104", (object)p.RucContribuyente ?? DBNull.Value),
                                        new SqlParameter("@razon104", (object)p.RazonSocialContribuyente ?? DBNull.Value),
                                        new SqlParameter("@archivo104", (object)p.ArchivoOrigen ?? DBNull.Value),
                                        new SqlParameter("@obs", (object)obsConArchivo ?? DBNull.Value),
                                        new SqlParameter("@usr", usuarioId));
                                }
                                else
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        SET QUOTED_IDENTIFIER ON;
                                        SET ANSI_NULLS ON;
                                        INSERT INTO dbo.GTArrastreIvaPeriodo (
                                            OrdenId, Anio, Mes, NumeroPeriodoSecuencia, NumeroVersion, EsVersionVigente,
                                            TipoDeclaracion, NumeroFormularioSRI, NumeroFormularioSustituye,
                                            Dec411, Dec419, Dec482, Dec499, Dec510, Dec519, Dec563, Dec564,
                                            Dec601, Dec602, Dec605, Dec606, Dec609, Dec613, Dec615, Dec617, Dec620,
                                            BaseDebitoAjustado, BaseCreditoAjustado, ImpuestoCausadoAjustado, CreditoMesAjustado,
                                            SaldoProxAdquisicionesAjustado, SaldoProxRetencionesAjustado, SubtotalPagarAjustado,
                                            ObservacionesAuditoria, UsuarioModifica
                                        ) VALUES (
                                            @ordenId, @anio, @mes, @sec, @ver, 1,
                                            ISNULL(@tipoDec, 'ORIGINAL'), @numForm, @numSust,
                                            @dec411, @dec419, @dec482, @dec499, @dec510, @dec519, @dec563, @dec564,
                                            @dec601, @dec602, @dec605, @dec606, @dec609, @dec613, @dec615, @dec617, @dec620,
                                            @baseDeb, @baseCred, @impCaus, @credMes,
                                            @saldoAdq, @saldoRet, @subPagar, @obs, @usr
                                        );",
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", p.Anio),
                                        new SqlParameter("@mes", p.Mes),
                                        new SqlParameter("@sec", p.NumeroPeriodoSecuencia),
                                        new SqlParameter("@ver", p.NumeroVersion > 0 ? p.NumeroVersion : 1),
                                        new SqlParameter("@tipoDec", (object)p.TipoDeclaracion ?? "ORIGINAL"),
                                        new SqlParameter("@numForm", (object)p.NumeroFormularioSRI ?? DBNull.Value),
                                        new SqlParameter("@numSust", (object)p.NumeroFormularioSustituye ?? DBNull.Value),
                                        new SqlParameter("@dec411", p.Dec411), new SqlParameter("@dec419", p.Dec419),
                                        new SqlParameter("@dec482", p.Dec482), new SqlParameter("@dec499", p.Dec499),
                                        new SqlParameter("@dec510", p.Dec510), new SqlParameter("@dec519", p.Dec519),
                                        new SqlParameter("@dec563", p.Dec563 > 0 ? p.Dec563 : 1.0000m), new SqlParameter("@dec564", p.Dec564),
                                        new SqlParameter("@dec601", p.Dec601), new SqlParameter("@dec602", p.Dec602),
                                        new SqlParameter("@dec605", p.Dec605), new SqlParameter("@dec606", p.Dec606),
                                        new SqlParameter("@dec609", p.Dec609), new SqlParameter("@dec613", p.Dec613),
                                        new SqlParameter("@dec615", p.Dec615), new SqlParameter("@dec617", p.Dec617),
                                        new SqlParameter("@dec620", p.Dec620),
                                        new SqlParameter("@baseDeb", p.BaseDebitoAjustado), new SqlParameter("@baseCred", p.BaseCreditoAjustado),
                                        new SqlParameter("@impCaus", p.ImpuestoCausadoAjustado), new SqlParameter("@credMes", p.CreditoMesAjustado),
                                        new SqlParameter("@saldoAdq", p.SaldoProxAdquisicionesAjustado), new SqlParameter("@saldoRet", p.SaldoProxRetencionesAjustado),
                                        new SqlParameter("@subPagar", p.SubtotalPagarAjustado),
                                        new SqlParameter("@obs", (object)obsConArchivo ?? DBNull.Value),
                                        new SqlParameter("@usr", usuarioId));
                                }
                            }

                            // 3. Reordenar NumeroPeriodoSecuencia cronológicamente sobre todas las versiones vigentes
                            foreach (var v in vigentes)
                            {
                                if (tieneColumnasPeriodicidad)
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        UPDATE dbo.GTArrastreIvaPeriodo
                                        SET NumeroPeriodoSecuencia = @sec
                                        WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes
                                          AND Periodicidad = @per AND Semestre = @sem AND EsVersionVigente = 1;",
                                        new SqlParameter("@sec", v.NumeroPeriodoSecuencia),
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", v.Anio),
                                        new SqlParameter("@mes", v.Mes),
                                        new SqlParameter("@per", v.Periodicidad),
                                        new SqlParameter("@sem", v.Semestre));
                                }
                                else
                                {
                                    db.Database.ExecuteSqlCommand(@"
                                        UPDATE dbo.GTArrastreIvaPeriodo
                                        SET NumeroPeriodoSecuencia = @sec
                                        WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND EsVersionVigente = 1;",
                                        new SqlParameter("@sec", v.NumeroPeriodoSecuencia),
                                        new SqlParameter("@ordenId", ordenId),
                                        new SqlParameter("@anio", v.Anio),
                                        new SqlParameter("@mes", v.Mes));
                                }
                            }

                            tx.Commit();
                        }
                        catch
                        {
                            tx.Rollback();
                            throw;
                        }
                    }
                }
            }

            CachePeriodosPorOrden[ordenId] = new List<ArrastrePeriodoDto>(vigentes);
            res.PeriodosVigentes = TablasDisponiblesEnBd() ? ObtenerPeriodos(ordenId) : vigentes;
            return res;
        }

        public void GuardarPeriodos(int ordenId, List<ArrastrePeriodoDto> periodos, int usuarioId)
        {
            if (periodos == null) return;

            if (usuarioId <= 0)
                usuarioId = 54; // Fallback admin para Foreign Key de Usuario

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        bool tieneColumnasExt = false;
                        try
                        {
                            tieneColumnasExt = db.Database.SqlQuery<int>(@"
                                SELECT CASE WHEN COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'ArchivoOrigen') IS NOT NULL 
                                             AND COL_LENGTH('dbo.GTArrastreIvaPeriodo', 'DetalleCasillasJson') IS NOT NULL THEN 1 ELSE 0 END").Single() == 1;
                        }
                        catch { }

                        using (var tx = db.Database.BeginTransaction())
                        {
                            try
                            {
                                foreach (var p in periodos)
                                {
                                    string obsConArchivo = p.ObservacionesAuditoria ?? string.Empty;
                                    if (!string.IsNullOrEmpty(p.ArchivoOrigen) && !obsConArchivo.Contains("[Archivo:"))
                                    {
                                        obsConArchivo = string.Format("[Archivo: {0}] {1}", p.ArchivoOrigen, obsConArchivo).Trim();
                                    }

                                    if (tieneColumnasExt)
                                    {
                                        db.Database.ExecuteSqlCommand(@"
                                            SET QUOTED_IDENTIFIER ON;
                                            SET ANSI_NULLS ON;

                                            IF EXISTS (SELECT 1 FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND EsVersionVigente = 1)
                                            BEGIN
                                                UPDATE dbo.GTArrastreIvaPeriodo
                                                SET TipoDeclaracion = ISNULL(@tipoDec, 'ORIGINAL'),
                                                    NumeroFormularioSRI = @numForm,
                                                    Dec411 = @dec411, Dec419 = @dec419, Dec482 = @dec482, Dec499 = @dec499,
                                                    Dec510 = @dec510, Dec519 = @dec519, Dec563 = @dec563, Dec564 = @dec564,
                                                    Dec601 = @dec601, Dec602 = @dec602, Dec605 = @dec605, Dec606 = @dec606,
                                                    Dec609 = @dec609, Dec613 = @dec613, Dec615 = @dec615, Dec617 = @dec617, Dec620 = @dec620,
                                                    BaseDebitoAjustado = @baseDeb, BaseCreditoAjustado = @baseCred,
                                                    ImpuestoCausadoAjustado = @impCaus, CreditoMesAjustado = @credMes,
                                                    SaldoProxAdquisicionesAjustado = @saldoAdq, SaldoProxRetencionesAjustado = @saldoRet,
                                                    SubtotalPagarAjustado = @subPagar,
                                                    DetalleCasillasJson = @casillas, RucContribuyente = @ruc104,
                                                    RazonSocialContribuyente = @razon104, ArchivoOrigen = @archivo104,
                                                    ObservacionesAuditoria = @obs,
                                                    UsuarioModifica = @usr, FechaModificacion = GETDATE()
                                                WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND EsVersionVigente = 1
                                            END
                                            ELSE
                                            BEGIN
                                                INSERT INTO dbo.GTArrastreIvaPeriodo (
                                                    OrdenId, Anio, Mes, NumeroPeriodoSecuencia, TipoDeclaracion, NumeroFormularioSRI,
                                                    Dec411, Dec419, Dec482, Dec499, Dec510, Dec519, Dec563, Dec564,
                                                    Dec601, Dec602, Dec605, Dec606, Dec609, Dec613, Dec615, Dec617, Dec620,
                                                    BaseDebitoAjustado, BaseCreditoAjustado, ImpuestoCausadoAjustado, CreditoMesAjustado,
                                                    SaldoProxAdquisicionesAjustado, SaldoProxRetencionesAjustado, SubtotalPagarAjustado,
                                                    DetalleCasillasJson, RucContribuyente, RazonSocialContribuyente, ArchivoOrigen,
                                                    ObservacionesAuditoria, UsuarioModifica
                                                ) VALUES (
                                                    @ordenId, @anio, @mes, @sec, ISNULL(@tipoDec, 'ORIGINAL'), @numForm,
                                                    @dec411, @dec419, @dec482, @dec499, @dec510, @dec519, @dec563, @dec564,
                                                    @dec601, @dec602, @dec605, @dec606, @dec609, @dec613, @dec615, @dec617, @dec620,
                                                    @baseDeb, @baseCred, @impCaus, @credMes,
                                                    @saldoAdq, @saldoRet, @subPagar,
                                                    @casillas, @ruc104, @razon104, @archivo104, @obs, @usr
                                                )
                                            END",
                                            new SqlParameter("@ordenId", ordenId),
                                            new SqlParameter("@anio", p.Anio),
                                            new SqlParameter("@mes", p.Mes),
                                            new SqlParameter("@sec", p.NumeroPeriodoSecuencia),
                                            new SqlParameter("@tipoDec", (object)p.TipoDeclaracion ?? "ORIGINAL"),
                                            new SqlParameter("@numForm", (object)p.NumeroFormularioSRI ?? DBNull.Value),
                                            new SqlParameter("@dec411", p.Dec411),
                                            new SqlParameter("@dec419", p.Dec419),
                                            new SqlParameter("@dec482", p.Dec482),
                                            new SqlParameter("@dec499", p.Dec499),
                                            new SqlParameter("@dec510", p.Dec510),
                                            new SqlParameter("@dec519", p.Dec519),
                                            new SqlParameter("@dec563", p.Dec563 > 0 ? p.Dec563 : 1.0000m),
                                            new SqlParameter("@dec564", p.Dec564),
                                            new SqlParameter("@dec601", p.Dec601),
                                            new SqlParameter("@dec602", p.Dec602),
                                            new SqlParameter("@dec605", p.Dec605),
                                            new SqlParameter("@dec606", p.Dec606),
                                            new SqlParameter("@dec609", p.Dec609),
                                            new SqlParameter("@dec613", p.Dec613),
                                            new SqlParameter("@dec615", p.Dec615),
                                            new SqlParameter("@dec617", p.Dec617),
                                            new SqlParameter("@dec620", p.Dec620),
                                            new SqlParameter("@baseDeb", p.BaseDebitoAjustado),
                                            new SqlParameter("@baseCred", p.BaseCreditoAjustado),
                                            new SqlParameter("@impCaus", p.ImpuestoCausadoAjustado),
                                            new SqlParameter("@credMes", p.CreditoMesAjustado),
                                            new SqlParameter("@saldoAdq", p.SaldoProxAdquisicionesAjustado),
                                            new SqlParameter("@saldoRet", p.SaldoProxRetencionesAjustado),
                                            new SqlParameter("@subPagar", p.SubtotalPagarAjustado),
                                            new SqlParameter("@casillas", (object)p.DetalleCasillasJson ?? DBNull.Value),
                                            new SqlParameter("@ruc104", (object)p.RucContribuyente ?? DBNull.Value),
                                            new SqlParameter("@razon104", (object)p.RazonSocialContribuyente ?? DBNull.Value),
                                            new SqlParameter("@archivo104", (object)p.ArchivoOrigen ?? DBNull.Value),
                                            new SqlParameter("@obs", (object)obsConArchivo ?? DBNull.Value),
                                            new SqlParameter("@usr", usuarioId));
                                    }
                                    else
                                    {
                                        db.Database.ExecuteSqlCommand(@"
                                            SET QUOTED_IDENTIFIER ON;
                                            SET ANSI_NULLS ON;

                                            IF EXISTS (SELECT 1 FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND EsVersionVigente = 1)
                                            BEGIN
                                                UPDATE dbo.GTArrastreIvaPeriodo
                                                SET TipoDeclaracion = ISNULL(@tipoDec, 'ORIGINAL'),
                                                    NumeroFormularioSRI = @numForm,
                                                    Dec411 = @dec411, Dec419 = @dec419, Dec482 = @dec482, Dec499 = @dec499,
                                                    Dec510 = @dec510, Dec519 = @dec519, Dec563 = @dec563, Dec564 = @dec564,
                                                    Dec601 = @dec601, Dec602 = @dec602, Dec605 = @dec605, Dec606 = @dec606,
                                                    Dec609 = @dec609, Dec613 = @dec613, Dec615 = @dec615, Dec617 = @dec617, Dec620 = @dec620,
                                                    BaseDebitoAjustado = @baseDeb, BaseCreditoAjustado = @baseCred,
                                                    ImpuestoCausadoAjustado = @impCaus, CreditoMesAjustado = @credMes,
                                                    SaldoProxAdquisicionesAjustado = @saldoAdq, SaldoProxRetencionesAjustado = @saldoRet,
                                                    SubtotalPagarAjustado = @subPagar,
                                                    ObservacionesAuditoria = @obs,
                                                    UsuarioModifica = @usr, FechaModificacion = GETDATE()
                                                WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND EsVersionVigente = 1
                                            END
                                            ELSE
                                            BEGIN
                                                INSERT INTO dbo.GTArrastreIvaPeriodo (
                                                    OrdenId, Anio, Mes, NumeroPeriodoSecuencia, TipoDeclaracion, NumeroFormularioSRI,
                                                    Dec411, Dec419, Dec482, Dec499, Dec510, Dec519, Dec563, Dec564,
                                                    Dec601, Dec602, Dec605, Dec606, Dec609, Dec613, Dec615, Dec617, Dec620,
                                                    BaseDebitoAjustado, BaseCreditoAjustado, ImpuestoCausadoAjustado, CreditoMesAjustado,
                                                    SaldoProxAdquisicionesAjustado, SaldoProxRetencionesAjustado, SubtotalPagarAjustado,
                                                    ObservacionesAuditoria, UsuarioModifica
                                                ) VALUES (
                                                    @ordenId, @anio, @mes, @sec, ISNULL(@tipoDec, 'ORIGINAL'), @numForm,
                                                    @dec411, @dec419, @dec482, @dec499, @dec510, @dec519, @dec563, @dec564,
                                                    @dec601, @dec602, @dec605, @dec606, @dec609, @dec613, @dec615, @dec617, @dec620,
                                                    @baseDeb, @baseCred, @impCaus, @credMes,
                                                    @saldoAdq, @saldoRet, @subPagar,
                                                    @obs, @usr
                                                )
                                            END",
                                            new SqlParameter("@ordenId", ordenId),
                                            new SqlParameter("@anio", p.Anio),
                                            new SqlParameter("@mes", p.Mes),
                                            new SqlParameter("@sec", p.NumeroPeriodoSecuencia),
                                            new SqlParameter("@tipoDec", (object)p.TipoDeclaracion ?? "ORIGINAL"),
                                            new SqlParameter("@numForm", (object)p.NumeroFormularioSRI ?? DBNull.Value),
                                            new SqlParameter("@dec411", p.Dec411),
                                            new SqlParameter("@dec419", p.Dec419),
                                            new SqlParameter("@dec482", p.Dec482),
                                            new SqlParameter("@dec499", p.Dec499),
                                            new SqlParameter("@dec510", p.Dec510),
                                            new SqlParameter("@dec519", p.Dec519),
                                            new SqlParameter("@dec563", p.Dec563 > 0 ? p.Dec563 : 1.0000m),
                                            new SqlParameter("@dec564", p.Dec564),
                                            new SqlParameter("@dec601", p.Dec601),
                                            new SqlParameter("@dec602", p.Dec602),
                                            new SqlParameter("@dec605", p.Dec605),
                                            new SqlParameter("@dec606", p.Dec606),
                                            new SqlParameter("@dec609", p.Dec609),
                                            new SqlParameter("@dec613", p.Dec613),
                                            new SqlParameter("@dec615", p.Dec615),
                                            new SqlParameter("@dec617", p.Dec617),
                                            new SqlParameter("@dec620", p.Dec620),
                                            new SqlParameter("@baseDeb", p.BaseDebitoAjustado),
                                            new SqlParameter("@baseCred", p.BaseCreditoAjustado),
                                            new SqlParameter("@impCaus", p.ImpuestoCausadoAjustado),
                                            new SqlParameter("@credMes", p.CreditoMesAjustado),
                                            new SqlParameter("@saldoAdq", p.SaldoProxAdquisicionesAjustado),
                                            new SqlParameter("@saldoRet", p.SaldoProxRetencionesAjustado),
                                            new SqlParameter("@subPagar", p.SubtotalPagarAjustado),
                                            new SqlParameter("@obs", (object)obsConArchivo ?? DBNull.Value),
                                            new SqlParameter("@usr", usuarioId));
                                    }
                                }
                                tx.Commit();
                            }
                            catch (Exception exTx)
                            {
                                tx.Rollback();
                                System.Diagnostics.Trace.TraceError("Rollback ejecutado en GuardarPeriodos: {0}", exTx);
                                throw;
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Fallo escritura BD GTArrastreIvaPeriodo: {0}", ex);
                    throw new InvalidOperationException("No se pudo guardar la información del Formulario 104 en la base de datos: " + ex.Message, ex);
                }
            }
            CachePeriodosPorOrden[ordenId] = new List<ArrastrePeriodoDto>(periodos);
        }

        public void GuardarSaldoInicialManual(int ordenId, decimal? monto, int usuarioId)
        {
            ExigirAsesor(usuarioId);
            if (monto < 0) throw new InvalidOperationException("El saldo inicial no puede ser negativo.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                ExigirEsquemaFuentes(db);
                int filas = db.Database.ExecuteSqlCommand(@"
UPDATE dbo.GTArrastreIvaPeriodo SET SaldoInicialManual=@monto,UsuarioModifica=@usr,FechaModificacion=GETDATE()
WHERE Id=(SELECT TOP (1) Id FROM dbo.GTArrastreIvaPeriodo WHERE OrdenId=@orden AND EsVersionVigente=1 ORDER BY Anio,Mes)",
                    new SqlParameter("@monto", (object)monto ?? DBNull.Value), new SqlParameter("@usr", usuarioId),
                    new SqlParameter("@orden", ordenId));
                if (filas == 0) throw new InvalidOperationException("Incorpore primero un Formulario 104.");
            }
        }

        public bool RetirarPeriodo(int ordenId, int anio, int mes)
        {
            bool retirado = false;
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        int rows = db.Database.ExecuteSqlCommand(@"
                            SET QUOTED_IDENTIFIER ON;
                            SET ANSI_NULLS ON;
                            DELETE FROM dbo.GTArrastreIvaPeriodo 
                            WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes",
                            new SqlParameter("@ordenId", ordenId),
                            new SqlParameter("@anio", anio),
                            new SqlParameter("@mes", mes));
                        retirado = rows > 0;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Error retirando periodo {0}/{1}: {2}", mes, anio, ex.Message);
                }
            }

            if (CachePeriodosPorOrden.ContainsKey(ordenId))
            {
                int antes = CachePeriodosPorOrden[ordenId].Count;
                CachePeriodosPorOrden[ordenId] = CachePeriodosPorOrden[ordenId]
                    .Where(p => !(p.Anio == anio && p.Mes == mes))
                    .ToList();
                if (!retirado && CachePeriodosPorOrden[ordenId].Count < antes)
                    retirado = true;
            }

            return retirado;
        }

        public int EliminarPeriodosFueraDeRango(int ordenId, int anioDesde, int mesDesde, int anioHasta, int mesHasta)
        {
            int eliminados = 0;
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        eliminados = db.Database.ExecuteSqlCommand(@"
                            SET QUOTED_IDENTIFIER ON;
                            SET ANSI_NULLS ON;

                            DELETE FROM dbo.GTArrastreIvaPeriodo 
                            WHERE OrdenId = @ordenId AND (
                                Anio < @anioDesde OR (Anio = @anioDesde AND Mes < @mesDesde) OR
                                Anio > @anioHasta OR (Anio = @anioHasta AND Mes > @mesHasta)
                            )",
                            new SqlParameter("@ordenId", ordenId),
                            new SqlParameter("@anioDesde", anioDesde),
                            new SqlParameter("@mesDesde", mesDesde),
                            new SqlParameter("@anioHasta", anioHasta),
                            new SqlParameter("@mesHasta", mesHasta));
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Error eliminando periodos fuera de rango: {0}", ex.Message);
                }
            }

            if (CachePeriodosPorOrden.ContainsKey(ordenId))
            {
                int antes = CachePeriodosPorOrden[ordenId].Count;
                CachePeriodosPorOrden[ordenId] = CachePeriodosPorOrden[ordenId]
                    .Where(p => (p.Anio > anioDesde || (p.Anio == anioDesde && p.Mes >= mesDesde)) &&
                                (p.Anio < anioHasta || (p.Anio == anioHasta && p.Mes <= mesHasta)))
                    .ToList();
                if (eliminados == 0)
                    eliminados = antes - CachePeriodosPorOrden[ordenId].Count;
            }

            return eliminados;
        }

        public int EliminarComprobantesPorPeriodo(int ordenId, int anio, int mes)
        {
            if (ordenId <= 0 || anio <= 0 || mes < 1 || mes > 12 || !TablasDisponiblesEnBd())
                return 0;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                db.Database.ExecuteSqlCommand(@"
                    SET QUOTED_IDENTIFIER ON;
                    SET ANSI_NULLS ON;
                    DELETE m
                    FROM dbo.GTArrastreIvaMovimientoComprobante m
                    INNER JOIN dbo.GTArrastreIvaComprobante c ON c.Id = m.ComprobanteId
                    WHERE c.OrdenId = @ordenId
                      AND c.PeriodoFiscalAnio = @anio
                      AND c.PeriodoFiscalMes = @mes;",
                    new SqlParameter("@ordenId", ordenId),
                    new SqlParameter("@anio", anio),
                    new SqlParameter("@mes", mes));

                int eliminados = db.Database.ExecuteSqlCommand(@"
                    SET QUOTED_IDENTIFIER ON;
                    SET ANSI_NULLS ON;
                    DELETE FROM dbo.GTArrastreIvaComprobante
                    WHERE OrdenId = @ordenId
                      AND PeriodoFiscalAnio = @anio
                      AND PeriodoFiscalMes = @mes;",
                    new SqlParameter("@ordenId", ordenId),
                    new SqlParameter("@anio", anio),
                    new SqlParameter("@mes", mes));

                tx.Commit();
                return eliminados;
            }
        }

        #region Resolución de Órdenes y Comprobantes en SQL Server

        public static int ResolverOrdenId(int ordenId, int ventaId)
        {
            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    // 1. Si llega OrdenId > 0, verificar existencia real en GTORDENESDEVOLUCIONES
                    if (ordenId > 0)
                    {
                        var existe = db.Database.SqlQuery<int>(@"
                            SELECT COUNT(1) FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK) 
                            WHERE Id = @ordenId",
                            new SqlParameter("@ordenId", ordenId)).FirstOrDefault();
                        if (existe > 0) return ordenId;
                    }

                    // 2. Si solo llega VentaId > 0, consultar la orden correspondiente mediante la relación real
                    if (ventaId > 0)
                    {
                        var ordenes = db.Database.SqlQuery<int>(@"
                            SELECT Id FROM dbo.GTORDENESDEVOLUCIONES WITH (NOLOCK) 
                            WHERE VentaId = @ventaId 
                            ORDER BY Id DESC",
                            new SqlParameter("@ventaId", ventaId)).ToList();

                        if (ordenes.Count == 1)
                        {
                            return ordenes[0];
                        }
                        else if (ordenes.Count > 1)
                        {
                            var ordenServicio = db.Database.SqlQuery<int>(@"
                                SELECT TOP (1) o.Id 
                                FROM dbo.GTORDENESDEVOLUCIONES o WITH (NOLOCK)
                                JOIN dbo.GTCLIENTESSERVICIOS v WITH (NOLOCK) ON v.sec = o.VentaId
                                WHERE o.VentaId = @ventaId AND v.idServicio IN (66, 67)
                                ORDER BY o.Id DESC",
                                new SqlParameter("@ventaId", ventaId)).FirstOrDefault();

                            if (ordenServicio > 0) return ordenServicio;
                            return ordenes[0];
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.TraceError("Error al resolver OrdenId: {0}", ex.Message);
            }

            // 3. NUNCA utilizar directamente VentaId como OrdenId
            return 0;
        }

        public static string NormalizarSerie(string valor, int longitud)
        {
            if (string.IsNullOrWhiteSpace(valor)) return new string('0', longitud);
            valor = valor.Trim();
            if (valor.Length > longitud) return valor.Substring(valor.Length - longitud);
            return valor.PadLeft(longitud, '0');
        }

        public ArrastreComprobanteDto BuscarComprobantePorClaveAcceso(string claveAcceso)
        {
            if (string.IsNullOrWhiteSpace(claveAcceso)) return null;
            claveAcceso = claveAcceso.Trim();
            if (claveAcceso.Length != 49) return null;

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        return db.Database.SqlQuery<ArrastreComprobanteDto>(@"
                            SELECT TOP (1) * 
                            FROM dbo.GTArrastreIvaComprobante WITH (NOLOCK)
                            WHERE ClaveAccesoSRI = @clave 
                              AND EstadoAuditoria NOT IN ('ANULADO', 'DESCARTADO')",
                            new SqlParameter("@clave", claveAcceso)).FirstOrDefault();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo búsqueda por ClaveAccesoSRI: {0}", ex.Message);
                }
            }
            return null;
        }

        public ArrastreComprobanteDto BuscarComprobanteExistente(int ordenId, string claveAcceso, string ruc, string estab, string pto, string sec)
        {
            if (!string.IsNullOrWhiteSpace(claveAcceso) && claveAcceso.Trim().Length == 49)
            {
                var porClave = BuscarComprobantePorClaveAcceso(claveAcceso.Trim());
                if (porClave != null) return porClave;
            }

            if (ordenId > 0 && !string.IsNullOrWhiteSpace(ruc) && !string.IsNullOrWhiteSpace(sec))
            {
                if (TablasDisponiblesEnBd())
                {
                    try
                    {
                        using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                        {
                            string secNorm = NormalizarSerie(sec, 9);
                            string estabNorm = !string.IsNullOrWhiteSpace(estab) ? NormalizarSerie(estab, 3) : "";
                            string ptoNorm = !string.IsNullOrWhiteSpace(pto) ? NormalizarSerie(pto, 3) : "";

                            var coincidencias = db.Database.SqlQuery<ArrastreComprobanteDto>(@"
                                SELECT TOP (2) *
                                FROM dbo.GTArrastreIvaComprobante WITH (NOLOCK)
                                WHERE OrdenId = @ordenId
                                  AND RucEmisor = @ruc
                                  AND (SecuencialRetencion = @sec OR SecuencialRetencion = @secNorm)
                                  AND (@estab = '' OR EstablecimientoRetencion = @estab OR EstablecimientoRetencion = @estabNorm)
                                  AND (@pto = '' OR PuntoEmisionRetencion = @pto OR PuntoEmisionRetencion = @ptoNorm)
                                  AND EstadoAuditoria NOT IN ('ANULADO', 'DESCARTADO', 'RECHAZADO')",
                                new SqlParameter("@ordenId", ordenId),
                                new SqlParameter("@ruc", ruc.Trim()),
                                new SqlParameter("@sec", sec.Trim()),
                                new SqlParameter("@secNorm", secNorm),
                                new SqlParameter("@estab", estab != null ? estab.Trim() : ""),
                                new SqlParameter("@estabNorm", estabNorm),
                                new SqlParameter("@pto", pto != null ? pto.Trim() : ""),
                                new SqlParameter("@ptoNorm", ptoNorm)).ToList();
                            if (coincidencias.Count > 1)
                                throw new InvalidOperationException("Hay varios registros activos del mismo emisor y número. Revise y rechace el duplicado antes de incorporar esta fuente.");
                            return coincidencias.SingleOrDefault();
                        }
                    }
                    catch (Exception ex)
                    {
                        throw new InvalidOperationException("No se pudo identificar un comprobante único: " + ex.Message, ex);
                    }
                }
            }

            return null;
        }

        public List<ArrastreComprobanteDto> ObtenerComprobantes(int ordenId)
        {
            if (ordenId <= 0) return new List<ArrastreComprobanteDto>();

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var lista = db.Database.SqlQuery<ArrastreComprobanteDto>(@"
                            SELECT 
                                c.*,
                                COALESCE(m.EstadoNuevo, 'PENDIENTE_REVISION') AS EstadoConciliacion,
                                COALESCE(m.Observaciones, 'Pendiente de cotejo') AS ObservacionConciliacion,
                                COALESCE(m.Id,0) AS MovimientoCotejoId,
                                CAST(CASE WHEN m.TipoDocumentoSustento = 'COTEJO_MANUAL' THEN 1 ELSE 0 END AS bit) AS ConciliacionValidadaManualmente
                            FROM dbo.GTArrastreIvaComprobante c WITH (NOLOCK)
                            LEFT JOIN (
                                SELECT Id, ComprobanteId, EstadoNuevo, Observaciones, TipoDocumentoSustento,
                                       ROW_NUMBER() OVER (PARTITION BY ComprobanteId ORDER BY FechaMovimiento DESC, Id DESC) as rn
                                FROM dbo.GTArrastreIvaMovimientoComprobante WITH (NOLOCK)
                                WHERE OrdenId = @ordenId AND TipoMovimiento = 'CONCILIACION'
                            ) m ON m.ComprobanteId = c.Id AND m.rn = 1
                            WHERE c.OrdenId = @ordenId AND c.EstadoAuditoria NOT IN ('ANULADO', 'DESCARTADO')
                            ORDER BY c.FechaEmisionRetencion",
                            new SqlParameter("@ordenId", ordenId)).ToList();
                        return lista;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Fallo lectura BD GTArrastreIvaComprobante: {0}", ex.Message);
                    throw new ApplicationException("Error al consultar comprobantes de retención desde SQL Server: " + ex.Message, ex);
                }
            }

            return new List<ArrastreComprobanteDto>();
        }

        public ArrastreComprobanteDto ObtenerComprobantePorId(int ordenId, int comprobanteId)
        {
            if (ordenId <= 0 || comprobanteId <= 0) return null;

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        return db.Database.SqlQuery<ArrastreComprobanteDto>(@"
                            SELECT 
                                c.*,
                                COALESCE(m.EstadoNuevo, 'PENDIENTE_REVISION') AS EstadoConciliacion,
                                COALESCE(m.Observaciones, 'Pendiente de cotejo') AS ObservacionConciliacion,
                                COALESCE(m.Id,0) AS MovimientoCotejoId,
                                CAST(CASE WHEN m.TipoDocumentoSustento = 'COTEJO_MANUAL' THEN 1 ELSE 0 END AS bit) AS ConciliacionValidadaManualmente
                            FROM dbo.GTArrastreIvaComprobante c WITH (NOLOCK)
                            LEFT JOIN (
                                SELECT Id, ComprobanteId, EstadoNuevo, Observaciones, TipoDocumentoSustento,
                                       ROW_NUMBER() OVER (PARTITION BY ComprobanteId ORDER BY FechaMovimiento DESC, Id DESC) as rn
                                FROM dbo.GTArrastreIvaMovimientoComprobante WITH (NOLOCK)
                                WHERE OrdenId = @ordenId AND TipoMovimiento = 'CONCILIACION'
                            ) m ON m.ComprobanteId = c.Id AND m.rn = 1
                            WHERE c.Id = @id AND c.OrdenId = @ordenId",
                            new SqlParameter("@id", comprobanteId),
                            new SqlParameter("@ordenId", ordenId)).FirstOrDefault();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura individual de comprobante #{0}: {1}", comprobanteId, ex.Message);
                }
            }
            return null;
        }

        private static void ExigirAsesor(int usuarioId)
        {
            int perfil = OrdenesDevolucionesGestionService.Perfil(usuarioId);
            if (usuarioId <= 0 || !OrdenesDevolucionesGestionService.PerfilDelArea(perfil, "ANALISIS"))
                throw new InvalidOperationException("Esta revisión requiere un usuario de Análisis o Administrador.");
        }

        public bool AprobarComprobante(int ordenId, int comprobanteId, int usuarioId, string justificacion = null, bool esMasivo = false)
        {
            ExigirAsesor(usuarioId);
            var comps = ObtenerComprobantes(ordenId);
            ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(comps);
            var comp = comps.FirstOrDefault(c => c.Id == comprobanteId);
            ArrastreIvaConciliacionService.ValidarAprobacion(comp, justificacion);
            if (comp.EsAprobado) return true;
            string motivoFinal = string.IsNullOrWhiteSpace(justificacion)
                ? (esMasivo
                    ? string.Format("Aprobación masiva (período {0:D2}/{1}) con soporte documental.", comp.PeriodoFiscalMes, comp.PeriodoFiscalAnio)
                    : "Aprobación técnica de soporte cotejado.")
                : justificacion.Trim();
            return CambiarAprobacion(comp, usuarioId, EstadoAprobacionComprobante.Aprobado, motivoFinal,
                esMasivo ? "REVISION_MASIVA_ASESOR" : "REVISION_ASESOR");
        }

        public bool RechazarComprobante(int ordenId, int comprobanteId, int usuarioId, string justificacion)
        {
            ExigirAsesor(usuarioId);
            if (string.IsNullOrWhiteSpace(justificacion))
                throw new InvalidOperationException("Registre el motivo del rechazo.");
            var comp = ObtenerComprobantePorId(ordenId, comprobanteId);
            if (comp == null) throw new InvalidOperationException("El comprobante no existe en la orden.");
            if (string.Equals(comp.EstadoAuditoria, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                return true;
            return CambiarAprobacion(comp, usuarioId, EstadoAprobacionComprobante.Rechazado, justificacion.Trim());
        }

        public int LimpiarRetencionesPendientes(int ordenId, int usuarioId)
        {
            if (ordenId <= 0) return 0;
            ExigirAsesor(usuarioId);

            if (!TablasDisponiblesEnBd()) return 0;

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                int retirados = db.Database.SqlQuery<int>(@"
SET NOCOUNT ON;
DECLARE @descartados TABLE (
    Id int,
    Anterior varchar(30),
    Numero varchar(60),
    ValorDisponible decimal(18,2)
);

UPDATE c
SET c.EstadoAuditoria = 'DESCARTADO'
OUTPUT inserted.Id, deleted.EstadoAuditoria,
       ISNULL(inserted.EstablecimientoRetencion, '001') + '-' + ISNULL(inserted.PuntoEmisionRetencion, '001') + '-' + ISNULL(inserted.SecuencialRetencion, '000000001'),
       CASE WHEN (inserted.ValorRetenidoTotal - inserted.ValorCompensado - inserted.ValorReservado - inserted.ValorSolicitado - inserted.ValorDevuelto - inserted.ValorRechazado) > 0
            THEN (inserted.ValorRetenidoTotal - inserted.ValorCompensado - inserted.ValorReservado - inserted.ValorSolicitado - inserted.ValorDevuelto - inserted.ValorRechazado)
            ELSE 0 END
INTO @descartados (Id, Anterior, Numero, ValorDisponible)
FROM dbo.GTArrastreIvaComprobante c WITH (UPDLOCK)
WHERE c.OrdenId = @orden
  AND c.EstadoAuditoria = 'PENDIENTE'
  AND ISNULL(c.ValorCompensado, 0) = 0
  AND ISNULL(c.ValorReservado, 0) = 0
  AND ISNULL(c.ValorSolicitado, 0) = 0
  AND ISNULL(c.ValorDevuelto, 0) = 0
  AND ISNULL(c.ValorRechazado, 0) = 0
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.GTArrastreIvaMovimientoComprobante m
      WHERE m.ComprobanteId = c.Id
        AND m.OrdenId = @orden
        AND m.TipoMovimiento IN ('APROBACION', 'RECHAZO', 'COMPENSACION', 'RESERVA', 'SOLICITUD', 'DEVOLUCION')
  );

INSERT INTO dbo.GTArrastreIvaMovimientoComprobante
(ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento, MontoMovimiento, SaldoDisponibleResultante,
 EstadoAnterior, EstadoNuevo, TipoDocumentoSustento, NumeroDocumentoSustento, Observaciones)
SELECT d.Id, @orden, GETDATE(), @usr, 'DESCARTE', 0, d.ValorDisponible,
       d.Anterior, 'DESCARTADO', 'LIMPIEZA_CARGA', d.Numero, 'Retirado por limpieza de carga activa en sección de retenciones (Hoja 4).'
FROM @descartados d;

SELECT COUNT(*) FROM @descartados;",
                    new SqlParameter("@orden", ordenId),
                    new SqlParameter("@usr", usuarioId)).Single();

                tx.Commit();
                return retirados;
            }
        }

        private static bool CambiarAprobacion(ArrastreComprobanteDto comp, int usuarioId, string estado, string motivo, string tipoSustento = "REVISION_ASESOR")
        {
            if (motivo.Length > 500) throw new InvalidOperationException("La justificación admite hasta 500 caracteres.");
            string sustento = string.IsNullOrWhiteSpace(tipoSustento) ? "REVISION_ASESOR" : tipoSustento.Trim().ToUpperInvariant();
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                int resultado = db.Database.SqlQuery<int>(@"
SET NOCOUNT ON;
DECLARE @cambios TABLE (Anterior varchar(30));
UPDATE dbo.GTArrastreIvaComprobante WITH (UPDLOCK)
SET EstadoAuditoria=@estado
OUTPUT deleted.EstadoAuditoria INTO @cambios
WHERE Id=@id AND OrdenId=@orden AND EstadoAuditoria=@anterior AND EstadoAuditoria<>@estado
 AND ISNULL((SELECT TOP (1) m.Id FROM dbo.GTArrastreIvaMovimientoComprobante m
 WHERE m.ComprobanteId=@id AND m.OrdenId=@orden AND m.TipoMovimiento='CONCILIACION' ORDER BY m.FechaMovimiento DESC,m.Id DESC),0)=@revision;
INSERT INTO dbo.GTArrastreIvaMovimientoComprobante
(ComprobanteId,OrdenId,FechaMovimiento,UsuarioId,TipoMovimiento,MontoMovimiento,SaldoDisponibleResultante,
 EstadoAnterior,EstadoNuevo,TipoDocumentoSustento,NumeroDocumentoSustento,Observaciones)
SELECT @id,@orden,GETDATE(),@usr,@tipo,0,@saldo,Anterior,@estado,@sustento,@numero,@motivo FROM @cambios;
SELECT CASE WHEN EXISTS(SELECT 1 FROM dbo.GTArrastreIvaComprobante WHERE Id=@id AND OrdenId=@orden AND EstadoAuditoria=@estado) THEN 1 ELSE 0 END;",
                    new SqlParameter("@id", comp.Id), new SqlParameter("@orden", comp.OrdenId),
                    new SqlParameter("@usr", usuarioId), new SqlParameter("@estado", estado),
                    new SqlParameter("@anterior", comp.EstadoAuditoria), new SqlParameter("@revision", comp.MovimientoCotejoId),
                    new SqlParameter("@tipo", estado == EstadoAprobacionComprobante.Aprobado ? "APROBACION" : "RECHAZO"),
                    new SqlParameter("@saldo", comp.ValorDisponible),
                    new SqlParameter("@sustento", sustento),
                    new SqlParameter("@numero", comp.NumeroComprobanteRetencionFormateado),
                    new SqlParameter("@motivo", motivo)).Single();
                tx.Commit();
                return resultado == 1;
            }
        }

        public ResultadoAprobacionMasivaDto AprobarComprobantesMasivo(int ordenId, List<int> comprobantesIds, int usuarioId, string justificacion = null, int anioFiltro = 0, int mesFiltro = 0)
        {
            var res = new ResultadoAprobacionMasivaDto();
            if (comprobantesIds == null || comprobantesIds.Count == 0 || ordenId <= 0)
                return res;

            ExigirAsesor(usuarioId);
            var idsUnicos = comprobantesIds.Where(x => x > 0).Distinct().ToList();
            res.TotalSeleccionados = idsUnicos.Count;
            if (res.TotalSeleccionados == 0)
                return res;

            var todosOrden = ObtenerComprobantes(ordenId) ?? new List<ArrastreComprobanteDto>();
            ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(todosOrden);
            foreach (var item in todosOrden)
            {
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(item, DateTime.Today);
            }
            var porId = todosOrden.ToDictionary(c => c.Id);

            foreach (var id in idsUnicos)
            {
                try
                {
                    if (!porId.TryGetValue(id, out ArrastreComprobanteDto comp) || comp == null)
                    {
                        comp = ObtenerComprobantePorId(ordenId, id);
                        if (comp != null) ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(comp, DateTime.Today);
                    }

                    if (comp == null)
                    {
                        res.OmitidosOtros++;
                        res.Mensajes.Add(string.Format("Comprobante #{0}: No encontrado o en estado no disponible en la orden.", id));
                        continue;
                    }

                    string motivoExclusion;
                    if (!ArrastreIvaConciliacionService.ValidarAprobacionMasiva(comp, anioFiltro, mesFiltro, out motivoExclusion))
                    {
                        if (string.Equals(comp.EstadoConciliacion, EstadoConciliacionComprobante.PosibleDuplicado, StringComparison.OrdinalIgnoreCase))
                            res.OmitidosPorDuplicado++;
                        else if (string.Equals(comp.EstadoConciliacion, EstadoConciliacionComprobante.DiferenciaValor, StringComparison.OrdinalIgnoreCase))
                            res.OmitidosPorDiferencia++;
                        else
                            res.OmitidosOtros++;

                        res.Mensajes.Add(string.Format("Comprobante #{0} ({1}): Excluido — {2}", id, comp.NumeroComprobanteRetencionFormateado, motivoExclusion));
                        continue;
                    }

                    bool ok = AprobarComprobante(ordenId, id, usuarioId, justificacion, esMasivo: true);
                    if (ok)
                    {
                        res.Aprobados++;
                        res.IdsAprobados.Add(id);
                    }
                    else
                    {
                        res.OmitidosOtros++;
                        res.Mensajes.Add(string.Format("Comprobante #{0} ({1}): No se pudo actualizar el estado en SQL Server.", id, comp.NumeroComprobanteRetencionFormateado));
                    }
                }
                catch (Exception ex)
                {
                    res.OmitidosOtros++;
                    res.Mensajes.Add(string.Format("Comprobante #{0}: Error — {1}", id, ex.Message));
                }
            }

            return res;
        }

        private static void RegistrarCotejo(Datos.DB_9AE444_facturacionAvEntities db, int ordenId, int comprobanteId,
            string estadoConciliacion, string detalle, int usrId, bool manual)
        {
            db.Database.ExecuteSqlCommand(@"
                INSERT INTO dbo.GTArrastreIvaMovimientoComprobante (
                    ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento,
                    MontoMovimiento, SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo,
                    TipoDocumentoSustento, NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                ) VALUES (
                    @ComprobanteId, @OrdenId, GETDATE(), @UsuarioId, 'CONCILIACION',
                    0, 0, 'COTEJO', @EstadoNuevo,
                    @TipoSustento, '', NULL, @Observaciones
                )",
                new SqlParameter("@ComprobanteId", comprobanteId),
                new SqlParameter("@OrdenId", ordenId),
                new SqlParameter("@UsuarioId", usrId),
                new SqlParameter("@EstadoNuevo", estadoConciliacion.Trim().ToUpperInvariant()),
                new SqlParameter("@TipoSustento", manual ? "COTEJO_MANUAL" : "COTEJO_SRI"),
                new SqlParameter("@Observaciones", !string.IsNullOrWhiteSpace(detalle) ? detalle.Trim() : "Cotejo de conciliación de retención"));
        }

        public void RegistrarConciliacionComprobante(int ordenId, int comprobanteId, string estadoConciliacion, string detalle, int usuarioId, bool manual = false)
        {
            if (ordenId <= 0 || comprobanteId <= 0 || string.IsNullOrWhiteSpace(estadoConciliacion))
                throw new InvalidOperationException("El comprobante y su estado de cotejo son obligatorios.");
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                RegistrarCotejo(db, ordenId, comprobanteId, estadoConciliacion, detalle, usuarioId > 0 ? usuarioId : 54, manual);
        }

        public bool JustificarDiferenciaConciliacion(int ordenId, int comprobanteId, int usuarioId, string justificacion)
        {
            if (ordenId <= 0 || comprobanteId <= 0)
                throw new ArgumentException("Parámetros ordenId y comprobanteId deben ser mayores a cero.");

            if (string.IsNullOrWhiteSpace(justificacion))
                throw new InvalidOperationException("Debe ingresar la justificación técnica de la diferencia para registrarla.");

            ExigirAsesor(usuarioId);
            if (justificacion.Length > 450) throw new InvalidOperationException("La justificación admite hasta 450 caracteres.");
            var comps = ObtenerComprobantes(ordenId);
            ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(comps);
            var comp = comps.FirstOrDefault(c => c.Id == comprobanteId);
            if (comp == null) throw new InvalidOperationException("El comprobante no existe en la orden.");
            if (comp.EstadoConciliacion == EstadoConciliacionComprobante.PosibleDuplicado)
                throw new InvalidOperationException("Rechace el registro duplicado incorrecto antes de justificar la coincidencia.");
            RegistrarConciliacionComprobante(ordenId, comprobanteId, EstadoConciliacionComprobante.Conciliado, "Diferencia justificada técnicamente: " + justificacion.Trim(), usuarioId, true);
            return true;
        }

        public bool ConfirmarCoincidenciaManual(int ordenId, int comprobanteId, int usuarioId, string detalle)
        {
            if (ordenId <= 0 || comprobanteId <= 0)
                throw new ArgumentException("Parámetros ordenId y comprobanteId deben ser mayores a cero.");

            int usrId = usuarioId > 0 ? usuarioId : 54;
            string obs = !string.IsNullOrWhiteSpace(detalle) ? detalle.Trim() : "Coincidencia confirmada manualmente por el asesor.";
            RegistrarConciliacionComprobante(ordenId, comprobanteId, EstadoConciliacionComprobante.Conciliado, obs, usrId, true);
            return true;
        }

        public bool MarcarParaRevision(int ordenId, int comprobanteId, int usuarioId, string motivo)
        {
            if (ordenId <= 0 || comprobanteId <= 0)
                throw new ArgumentException("Parámetros ordenId y comprobanteId deben ser mayores a cero.");

            int usrId = usuarioId > 0 ? usuarioId : 54;
            string obs = !string.IsNullOrWhiteSpace(motivo) ? motivo.Trim() : "Marcado para revisión manual por discrepancia.";
            RegistrarConciliacionComprobante(ordenId, comprobanteId, EstadoConciliacionComprobante.PendienteRevision, obs, usrId);
            return true;
        }

        public ResultadoImportacionListadoSriDto ImportarListadoSri(int ordenId, List<ArrastreComprobanteDto> comprobantesSri, int usuarioId, ResultadoExtraccionListadoSriDto extraccionInfo = null)
        {
            var res = new ResultadoImportacionListadoSriDto();
            if (extraccionInfo != null)
            {
                res.TotalLeidos = extraccionInfo.TotalFilasDetectadas;
                res.ComprobantesValidos = extraccionInfo.ComprobantesValidos;
                res.DuplicadosDetectados = extraccionInfo.DuplicadosEnArchivo;
                res.RegistrosInvalidos = extraccionInfo.RegistrosConErrores;
                if (extraccionInfo.ColumnasDetectadas != null) res.ColumnasDetectadas.AddRange(extraccionInfo.ColumnasDetectadas);
                if (extraccionInfo.PeriodosIdentificados != null) res.PeriodosFiscalesIdentificados.AddRange(extraccionInfo.PeriodosIdentificados);
                if (extraccionInfo.Errores != null) res.Errores.AddRange(extraccionInfo.Errores);
            }

            if ((comprobantesSri == null || comprobantesSri.Count == 0) || ordenId <= 0)
            {
                res.Mensaje = res.RegistrosInvalidos > 0
                    ? string.Format("No se incorporaron registros ({0} filas detectadas, {1} duplicados, {2} con errores).", res.TotalLeidos, res.DuplicadosDetectados, res.RegistrosInvalidos)
                    : "No hay registros para importar.";
                return res;
            }

            if (extraccionInfo == null)
            {
                res.TotalLeidos = comprobantesSri.Count;
                res.ComprobantesValidos = comprobantesSri.Count;
            }
            int usrId = usuarioId > 0 ? usuarioId : 54;
            var clavesProcesadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var cSri in comprobantesSri)
            {
                try
                {
                    res.TotalMontoRetenido += (cSri.ValorRetenidoSri ?? cSri.ValorRetenidoTotal);

                    // 1. Control de duplicados intra-lote
                    string claveLote = !string.IsNullOrEmpty(cSri.ClaveAccesoSRI)
                        ? cSri.ClaveAccesoSRI
                        : string.Format("{0}-{1}-{2}-{3}", cSri.RucEmisor, cSri.EstablecimientoRetencion, cSri.PuntoEmisionRetencion, cSri.SecuencialRetencion);

                    if (clavesProcesadas.Contains(claveLote))
                    {
                        res.DuplicadosDetectados++;
                        continue;
                    }
                    clavesProcesadas.Add(claveLote);

                    // 2. Evitar reimportar comprobantes ya registrados desde Listado SRI en la misma orden
                    var existente = BuscarComprobanteExistente(ordenId, cSri.ClaveAccesoSRI, cSri.RucEmisor,
                        cSri.EstablecimientoRetencion, cSri.PuntoEmisionRetencion, cSri.SecuencialRetencion);
                    if (existente != null && existente.OrdenId == ordenId && existente.ExisteEnLevantamientoSri)
                    {
                        res.DuplicadosDetectados++;
                        continue;
                    }

                    // 3. Incorporar nuevo o complementar XML/PDF previo sin duplicar
                    bool actualizado;
                    IncorporarComprobante(ordenId, cSri, usrId, out actualizado);
                    if (actualizado) res.ComprobantesCoincidentesActualizados++;
                    else res.ComprobantesNuevosPersistidos++;
                }
                catch (Exception ex)
                {
                    res.RegistrosInvalidos++;
                    res.Errores.Add(string.Format("Registro RUC {0} Sec {1}: {2}", cSri.RucEmisor, cSri.SecuencialRetencion, ex.Message));
                }
            }

            res.EsExitoso = (res.ComprobantesCoincidentesActualizados > 0 || res.ComprobantesNuevosPersistidos > 0);
            res.Mensaje = string.Format(
                "Listado SRI procesado: {0} filas detectadas, {1} válidas, {2} incorporadas ({3} nuevas, {4} conciliadas con XML/PDF), {5} duplicados omitidos, {6} con errores.",
                res.TotalLeidos,
                res.ComprobantesValidos,
                res.ComprobantesNuevosPersistidos + res.ComprobantesCoincidentesActualizados,
                res.ComprobantesNuevosPersistidos,
                res.ComprobantesCoincidentesActualizados,
                res.DuplicadosDetectados,
                res.RegistrosInvalidos);

            return res;
        }

        private static SqlParameter[] ParametrosFuentes(ArrastreComprobanteDto c)
        {
            return new[] {
                new SqlParameter("@OrigenDato", (object)c.OrigenDato ?? DBNull.Value),
                new SqlParameter("@ExisteEnXml", c.ExisteEnXml),
                new SqlParameter("@ExisteEnLevantamientoSri", c.ExisteEnLevantamientoSri),
                new SqlParameter("@ExisteEnPdf", c.ExisteEnPdf),
                new SqlParameter("@ValorRetenidoXml", (object)c.ValorRetenidoXml ?? DBNull.Value),
                new SqlParameter("@ValorRetenidoSri", (object)c.ValorRetenidoSri ?? DBNull.Value),
                new SqlParameter("@ValorRetenidoPdf", (object)c.ValorRetenidoPdf ?? DBNull.Value),
                new SqlParameter("@DiferenciaValorSriVsXml", c.DiferenciaValorSriVsXml),
                new SqlParameter("@ObservacionesAuditoria", (object)c.ObservacionesAuditoria ?? DBNull.Value)
            };
        }

        public int IncorporarComprobante(int ordenId, ArrastreComprobanteDto fuente, int usuarioId)
        {
            bool actualizado;
            return IncorporarComprobante(ordenId, fuente, usuarioId, out actualizado);
        }

        public int IncorporarComprobante(int ordenId, ArrastreComprobanteDto fuente, int usuarioId, out bool actualizado)
        {
            var existente = BuscarComprobanteExistente(ordenId, fuente.ClaveAccesoSRI, fuente.RucEmisor,
                fuente.EstablecimientoRetencion, fuente.PuntoEmisionRetencion, fuente.SecuencialRetencion);
            actualizado = existente != null;
            if (existente != null && existente.OrdenId != ordenId)
                throw new InvalidOperationException("El comprobante ya está registrado en otra orden.");
            if (existente == null)
            {
                ArrastreIvaConciliacionService.IncorporarFuente(fuente, fuente);
                int id = AgregarComprobante(ordenId, fuente, usuarioId);
                return id;
            }

            existente = ObtenerComprobantePorId(ordenId, existente.Id);
            if (!string.IsNullOrWhiteSpace(existente.ClaveAccesoSRI) && !string.IsNullOrWhiteSpace(fuente.ClaveAccesoSRI) &&
                existente.ClaveAccesoSRI != fuente.ClaveAccesoSRI)
                throw new InvalidOperationException("El emisor y número coinciden, pero las claves de acceso son distintas. Revise las fuentes antes de incorporarlas.");

            bool xmlCompletaRegistroPdf = !existente.ExisteEnXml && !existente.ExisteEnLevantamientoSri && existente.ExisteEnPdf &&
                fuente.ExisteEnXml && !string.IsNullOrWhiteSpace(existente.ClaveAccesoSRI) &&
                existente.ClaveAccesoSRI == fuente.ClaveAccesoSRI;

            if (!xmlCompletaRegistroPdf && (
                existente.RucEmisor != fuente.RucEmisor ||
                NormalizarSerie(existente.EstablecimientoRetencion, 3) != NormalizarSerie(fuente.EstablecimientoRetencion, 3) ||
                NormalizarSerie(existente.PuntoEmisionRetencion, 3) != NormalizarSerie(fuente.PuntoEmisionRetencion, 3) ||
                NormalizarSerie(existente.SecuencialRetencion, 9) != NormalizarSerie(fuente.SecuencialRetencion, 9)))
                throw new InvalidOperationException("La clave coincide con un comprobante de otro emisor o número. Revise el archivo.");
            string estadoAnterior = existente.EstadoAuditoria;
            int revisionAnterior = existente.MovimientoCotejoId;
            ArrastreIvaConciliacionService.IncorporarFuente(existente, fuente);
            if (!ActualizarComprobante(ordenId, existente, usuarioId, estadoAnterior, revisionAnterior))
                throw new InvalidOperationException("El comprobante cambió durante la carga. Actualice la pantalla y revise nuevamente su fuente.");
            return existente.Id;
        }

        public int AgregarComprobante(int ordenId, ArrastreComprobanteDto comp, int usuarioId)
        {
            if (comp == null)
                throw new ArgumentNullException("comp", "El comprobante no puede ser nulo.");

            if (ordenId <= 0)
                throw new ArgumentException("El OrdenId debe ser mayor a cero y corresponder a una orden válida en GTORDENESDEVOLUCIONES.", "ordenId");

            // Validar que la orden existe realmente en GTORDENESDEVOLUCIONES para evitar error de FK
            int ordenValida = ResolverOrdenId(ordenId, 0);
            if (ordenValida <= 0)
                throw new InvalidOperationException(string.Format("La orden #{0} no existe en la tabla GTORDENESDEVOLUCIONES. No es posible asociar el comprobante.", ordenId));

            // Validar campos obligatorios de negocio
            if (string.IsNullOrWhiteSpace(comp.RucEmisor))
                throw new InvalidOperationException("El RUC del emisor es obligatorio.");
            string ruc = comp.RucEmisor.Trim();

            string razon = !string.IsNullOrWhiteSpace(comp.RazonSocialEmisor) ? comp.RazonSocialEmisor.Trim() : "EMISOR NO ESPECIFICADO";
            if (razon.Length > 200) razon = razon.Substring(0, 200);

            // Normalizar series
            string estabRet = NormalizarSerie(comp.EstablecimientoRetencion, 3);
            string ptoRet = NormalizarSerie(comp.PuntoEmisionRetencion, 3);
            string secRet = NormalizarSerie(comp.SecuencialRetencion, 9);

            string estabFac = NormalizarSerie(comp.EstablecimientoFactura, 3);
            string ptoFac = NormalizarSerie(comp.PuntoEmisionFactura, 3);
            string secFac = NormalizarSerie(comp.SecuencialFactura, 9);

            string tipoCompRetenido = !string.IsNullOrWhiteSpace(comp.TipoComprobanteRetenido) ? comp.TipoComprobanteRetenido.Trim() : "01";
            if (tipoCompRetenido.Length > 2) tipoCompRetenido = tipoCompRetenido.Substring(0, 2);

            DateTime fechaRet = comp.FechaEmisionRetencion > DateTime.MinValue ? comp.FechaEmisionRetencion : DateTime.Today;
            DateTime fechaFac = comp.FechaEmisionFactura > DateTime.MinValue ? comp.FechaEmisionFactura : fechaRet;
            DateTime fechaPago = comp.FechaPagoEfectiva > DateTime.MinValue ? comp.FechaPagoEfectiva : fechaRet;

            int anio = comp.PeriodoFiscalAnio > 0 ? comp.PeriodoFiscalAnio : fechaRet.Year;
            int mes = comp.PeriodoFiscalMes > 0 ? comp.PeriodoFiscalMes : fechaRet.Month;

            decimal porc = comp.PorcentajeRetencion;
            if (porc < 0) porc = 0;
            if (porc > 100) porc = 100;

            decimal baseImp = comp.BaseImponible >= 0 ? comp.BaseImponible : 0;
            decimal valRet = comp.ValorRetenidoTotal >= 0 ? comp.ValorRetenidoTotal : 0;
            if (valRet == 0 && baseImp > 0 && porc > 0)
                valRet = Math.Round(baseImp * (porc / 100m), 2);

            decimal compen = comp.ValorCompensado >= 0 ? comp.ValorCompensado : 0;
            decimal reserv = comp.ValorReservado >= 0 ? comp.ValorReservado : 0;
            decimal solic = comp.ValorSolicitado >= 0 ? comp.ValorSolicitado : 0;
            decimal devuel = comp.ValorDevuelto >= 0 ? comp.ValorDevuelto : 0;
            decimal rechaz = comp.ValorRechazado >= 0 ? comp.ValorRechazado : 0;

            // Restricción de saldo: la suma de saldos no puede superar el valor retenido total
            if (compen + reserv + solic + devuel + rechaz > valRet)
            {
                compen = 0; reserv = 0; solic = 0; devuel = 0; rechaz = 0;
            }

            string estadoAudit = !string.IsNullOrWhiteSpace(comp.EstadoAuditoria) ? comp.EstadoAuditoria.Trim() : "REGISTRADO";
            if (estadoAudit.Length > 30) estadoAudit = estadoAudit.Substring(0, 30);

            string claveAcceso = !string.IsNullOrWhiteSpace(comp.ClaveAccesoSRI) ? comp.ClaveAccesoSRI.Trim() : null;
            if (claveAcceso != null && claveAcceso.Length != 49) claveAcceso = null;

            string autFisica = !string.IsNullOrWhiteSpace(comp.NumeroAutorizacionFisica) ? comp.NumeroAutorizacionFisica.Trim() : null;
            if (autFisica != null && autFisica.Length > 37) autFisica = autFisica.Substring(0, 37);

            bool esElectronico = comp.EsElectronico;
            if (!string.IsNullOrEmpty(claveAcceso)) esElectronico = true;

            int usrId = usuarioId > 0 ? usuarioId : (comp.UsuarioCarga > 0 ? comp.UsuarioCarga : 54);

            // Control previo de duplicidad por clave de acceso
            if (!string.IsNullOrEmpty(claveAcceso))
            {
                var existente = BuscarComprobantePorClaveAcceso(claveAcceso);
                if (existente != null)
                {
                    if (existente.OrdenId == ordenId)
                    {
                        comp.Id = existente.Id;
                        throw new InvalidOperationException(string.Format("El comprobante con clave de acceso {0} ya se encuentra registrado en este trámite (ID #{1}).", claveAcceso, existente.Id));
                    }
                    else
                    {
                        throw new InvalidOperationException(string.Format("El comprobante con clave de acceso {0} ya está registrado en otro trámite (Orden #{1}). No se permite duplicar comprobantes entre trámites.", claveAcceso, existente.OrdenId));
                    }
                }
            }

            if (!TablasDisponiblesEnBd())
                throw new InvalidOperationException("Las tablas de persistencia tributaria no están disponibles en la base de datos.");

            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                using (var tx = db.Database.BeginTransaction())
                {
                    ExigirEsquemaFuentes(db);
                    const string sqlInsertComp = @"
                        INSERT INTO dbo.GTArrastreIvaComprobante (
                            OrdenId, ExpedienteDocumentoId, RucEmisor, RazonSocialEmisor,
                            TipoComprobanteRetenido, EstablecimientoFactura, PuntoEmisionFactura, SecuencialFactura, FechaEmisionFactura,
                            EsElectronico, ClaveAccesoSRI, NumeroAutorizacionFisica,
                            EstablecimientoRetencion, PuntoEmisionRetencion, SecuencialRetencion,
                            FechaEmisionRetencion, FechaPagoEfectiva,
                            BaseImponible, PorcentajeRetencion, ValorRetenidoTotal,
                            ValorCompensado, ValorReservado, ValorSolicitado, ValorDevuelto, ValorRechazado,
                            PeriodoFiscalAnio, PeriodoFiscalMes,
                            EstadoAuditoria, AlertaCaducidad5Anios, HashSha256Documento,
                            UsuarioCarga, FechaCarga, OrigenDato, ExisteEnXml, ExisteEnLevantamientoSri, ExisteEnPdf,
                            ValorRetenidoXml, ValorRetenidoSri, ValorRetenidoPdf, DiferenciaValorSriVsXml, ObservacionesAuditoria
                        ) VALUES (
                            @OrdenId, @ExpedienteDocumentoId, @RucEmisor, @RazonSocialEmisor,
                            @TipoComprobanteRetenido, @EstablecimientoFactura, @PuntoEmisionFactura, @SecuencialFactura, @FechaEmisionFactura,
                            @EsElectronico, @ClaveAccesoSRI, @NumeroAutorizacionFisica,
                            @EstablecimientoRetencion, @PuntoEmisionRetencion, @SecuencialRetencion,
                            @FechaEmisionRetencion, @FechaPagoEfectiva,
                            @BaseImponible, @PorcentajeRetencion, @ValorRetenidoTotal,
                            @ValorCompensado, @ValorReservado, @ValorSolicitado, @ValorDevuelto, @ValorRechazado,
                            @PeriodoFiscalAnio, @PeriodoFiscalMes,
                            @EstadoAuditoria, @AlertaCaducidad5Anios, @HashSha256Documento,
                            @UsuarioCarga, GETDATE(), @OrigenDato, @ExisteEnXml, @ExisteEnLevantamientoSri, @ExisteEnPdf,
                            @ValorRetenidoXml, @ValorRetenidoSri, @ValorRetenidoPdf, @DiferenciaValorSriVsXml, @ObservacionesAuditoria
                        );
                        SELECT CAST(SCOPE_IDENTITY() AS INT);";

                    var parametros = new List<SqlParameter>
                    {
                        new SqlParameter("@OrdenId", ordenId),
                        new SqlParameter("@ExpedienteDocumentoId", (object)comp.ExpedienteDocumentoId ?? DBNull.Value),
                        new SqlParameter("@RucEmisor", ruc),
                        new SqlParameter("@RazonSocialEmisor", razon),
                        new SqlParameter("@TipoComprobanteRetenido", tipoCompRetenido),
                        new SqlParameter("@EstablecimientoFactura", estabFac),
                        new SqlParameter("@PuntoEmisionFactura", ptoFac),
                        new SqlParameter("@SecuencialFactura", secFac),
                        new SqlParameter("@FechaEmisionFactura", fechaFac),
                        new SqlParameter("@EsElectronico", esElectronico),
                        new SqlParameter("@ClaveAccesoSRI", (object)claveAcceso ?? DBNull.Value),
                        new SqlParameter("@NumeroAutorizacionFisica", (object)autFisica ?? DBNull.Value),
                        new SqlParameter("@EstablecimientoRetencion", estabRet),
                        new SqlParameter("@PuntoEmisionRetencion", ptoRet),
                        new SqlParameter("@SecuencialRetencion", secRet),
                        new SqlParameter("@FechaEmisionRetencion", fechaRet),
                        new SqlParameter("@FechaPagoEfectiva", fechaPago),
                        new SqlParameter("@BaseImponible", baseImp),
                        new SqlParameter("@PorcentajeRetencion", porc),
                        new SqlParameter("@ValorRetenidoTotal", valRet),
                        new SqlParameter("@ValorCompensado", compen),
                        new SqlParameter("@ValorReservado", reserv),
                        new SqlParameter("@ValorSolicitado", solic),
                        new SqlParameter("@ValorDevuelto", devuel),
                        new SqlParameter("@ValorRechazado", rechaz),
                        new SqlParameter("@PeriodoFiscalAnio", anio),
                        new SqlParameter("@PeriodoFiscalMes", mes),
                        new SqlParameter("@EstadoAuditoria", estadoAudit),
                        new SqlParameter("@AlertaCaducidad5Anios", comp.AlertaCaducidad5Anios),
                        new SqlParameter("@HashSha256Documento", (object)comp.HashSha256Documento ?? DBNull.Value),
                        new SqlParameter("@UsuarioCarga", usrId)
                    };

                    parametros.AddRange(ParametrosFuentes(comp));
                    int nuevoId = db.Database.SqlQuery<int>(sqlInsertComp, parametros.ToArray()).FirstOrDefault();
                    if (nuevoId <= 0)
                        throw new InvalidOperationException("No se pudo obtener el identificador generado para el comprobante en SQL Server.");

                    comp.Id = nuevoId;
                    comp.OrdenId = ordenId;
                    comp.EstablecimientoRetencion = estabRet;
                    comp.PuntoEmisionRetencion = ptoRet;
                    comp.SecuencialRetencion = secRet;
                    comp.PeriodoFiscalAnio = anio;
                    comp.PeriodoFiscalMes = mes;
                    comp.UsuarioCarga = usrId;

                    // Registrar movimiento inicial de ingreso en SQL
                    try
                    {
                        const string sqlInsertMov = @"
                            INSERT INTO dbo.GTArrastreIvaMovimientoComprobante (
                                ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento,
                                MontoMovimiento, SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo,
                                TipoDocumentoSustento, NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                            ) VALUES (
                                @ComprobanteId, @OrdenId, GETDATE(), @UsuarioId, @TipoMovimiento,
                                @MontoMovimiento, @SaldoDisponibleResultante, @EstadoAnterior, @EstadoNuevo,
                                @TipoDocumentoSustento, @NumeroDocumentoSustento, @ExpedienteDocumentoId, @Observaciones
                            );";

                        db.Database.ExecuteSqlCommand(sqlInsertMov,
                            new SqlParameter("@ComprobanteId", nuevoId),
                            new SqlParameter("@OrdenId", ordenId),
                            new SqlParameter("@UsuarioId", usrId),
                            new SqlParameter("@TipoMovimiento", "INGRESO_ORIGINAL"),
                            new SqlParameter("@MontoMovimiento", valRet),
                            new SqlParameter("@SaldoDisponibleResultante", valRet),
                            new SqlParameter("@EstadoAnterior", "NUEVO"),
                            new SqlParameter("@EstadoNuevo", estadoAudit),
                            new SqlParameter("@TipoDocumentoSustento", esElectronico ? "XML_ELECTRONICO" : "FISICO"),
                            new SqlParameter("@NumeroDocumentoSustento", string.Format("{0}-{1}-{2}", estabRet, ptoRet, secRet)),
                            new SqlParameter("@ExpedienteDocumentoId", (object)comp.ExpedienteDocumentoId ?? DBNull.Value),
                            new SqlParameter("@Observaciones", "Carga inicial de retención persistida en SQL Server"));
                    }
                    catch (Exception exMov)
                    {
                        throw new InvalidOperationException("No se pudo registrar la trazabilidad del comprobante.", exMov);
                    }

                    RegistrarCotejo(db, ordenId, nuevoId, comp.EstadoConciliacion, comp.ObservacionConciliacion, usrId, false);
                    tx.Commit();
                    return nuevoId;
                }
            }
            catch (SqlException sqlEx)
            {
                if (sqlEx.Number == 2601 || sqlEx.Number == 2627)
                {
                    if (sqlEx.Message.Contains("UQ_GTArrastreIvaComprobante_ElectronicoGlobal"))
                    {
                        throw new InvalidOperationException("No se puede registrar el comprobante: la Clave de Acceso SRI ya existe registrada en la base de datos.");
                    }
                    if (sqlEx.Message.Contains("UQ_GTArrastreIvaComprobante_FisicoGlobal"))
                    {
                        throw new InvalidOperationException("No se puede registrar el comprobante físico: ya existe registrado con el mismo RUC, numeración y autorización física.");
                    }
                    throw new InvalidOperationException("Violación de clave única en la base de datos: el comprobante ya se encuentra registrado.");
                }
                if (sqlEx.Number == 547)
                {
                    throw new InvalidOperationException("Error de clave foránea al registrar el comprobante. Verifique que la Orden #" + ordenId + " sea válida.");
                }
                throw;
            }
        }

        public List<int> AgregarComprobantesMasivo(int ordenId, List<ArrastreComprobanteDto> comprobantes, int usuarioId)
        {
            var idsGenerados = new List<int>();
            if (comprobantes == null || comprobantes.Count == 0)
                return idsGenerados;

            if (ordenId <= 0)
                throw new ArgumentException("El OrdenId debe ser mayor a cero y corresponder a una orden válida en GTORDENESDEVOLUCIONES.", "ordenId");

            int ordenValida = ResolverOrdenId(ordenId, 0);
            if (ordenValida <= 0)
                throw new InvalidOperationException(string.Format("La orden #{0} no existe en la tabla GTORDENESDEVOLUCIONES. No es posible asociar el lote de comprobantes.", ordenId));

            if (!TablasDisponiblesEnBd())
                throw new InvalidOperationException("Las tablas de persistencia tributaria no están disponibles en la base de datos.");

            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                using (var tx = db.Database.BeginTransaction())
                {
                    try
                    {
                        const string sqlInsertComp = @"
                            INSERT INTO dbo.GTArrastreIvaComprobante (
                                OrdenId, ExpedienteDocumentoId, RucEmisor, RazonSocialEmisor,
                                TipoComprobanteRetenido, EstablecimientoFactura, PuntoEmisionFactura, SecuencialFactura, FechaEmisionFactura,
                                EsElectronico, ClaveAccesoSRI, NumeroAutorizacionFisica,
                                EstablecimientoRetencion, PuntoEmisionRetencion, SecuencialRetencion,
                                FechaEmisionRetencion, FechaPagoEfectiva,
                                BaseImponible, PorcentajeRetencion, ValorRetenidoTotal,
                                ValorCompensado, ValorReservado, ValorSolicitado, ValorDevuelto, ValorRechazado,
                                PeriodoFiscalAnio, PeriodoFiscalMes,
                                EstadoAuditoria, AlertaCaducidad5Anios, HashSha256Documento,
                                UsuarioCarga, FechaCarga
                            ) VALUES (
                                @OrdenId, @ExpedienteDocumentoId, @RucEmisor, @RazonSocialEmisor,
                                @TipoComprobanteRetenido, @EstablecimientoFactura, @PuntoEmisionFactura, @SecuencialFactura, @FechaEmisionFactura,
                                @EsElectronico, @ClaveAccesoSRI, @NumeroAutorizacionFisica,
                                @EstablecimientoRetencion, @PuntoEmisionRetencion, @SecuencialRetencion,
                                @FechaEmisionRetencion, @FechaPagoEfectiva,
                                @BaseImponible, @PorcentajeRetencion, @ValorRetenidoTotal,
                                @ValorCompensado, @ValorReservado, @ValorSolicitado, @ValorDevuelto, @ValorRechazado,
                                @PeriodoFiscalAnio, @PeriodoFiscalMes,
                                @EstadoAuditoria, @AlertaCaducidad5Anios, @HashSha256Documento,
                                @UsuarioCarga, GETDATE()
                            );
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        const string sqlInsertMov = @"
                            INSERT INTO dbo.GTArrastreIvaMovimientoComprobante (
                                ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento,
                                MontoMovimiento, SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo,
                                TipoDocumentoSustento, NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                            ) VALUES (
                                @ComprobanteId, @OrdenId, GETDATE(), @UsuarioId, @TipoMovimiento,
                                @MontoMovimiento, @SaldoDisponibleResultante, @EstadoAnterior, @EstadoNuevo,
                                @TipoDocumentoSustento, @NumeroDocumentoSustento, @ExpedienteDocumentoId, @Observaciones
                            );";

                        var clavesEnLote = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                        foreach (var comp in comprobantes)
                        {
                            if (comp == null)
                                throw new ArgumentNullException("comp", "El comprobante en el lote no puede ser nulo.");

                            if (string.IsNullOrWhiteSpace(comp.RucEmisor))
                                throw new InvalidOperationException("El RUC del emisor es obligatorio en todos los comprobantes del lote.");

                            string ruc = comp.RucEmisor.Trim();
                            string razon = !string.IsNullOrWhiteSpace(comp.RazonSocialEmisor) ? comp.RazonSocialEmisor.Trim() : "EMISOR NO ESPECIFICADO";
                            if (razon.Length > 200) razon = razon.Substring(0, 200);

                            string estabRet = NormalizarSerie(comp.EstablecimientoRetencion, 3);
                            string ptoRet = NormalizarSerie(comp.PuntoEmisionRetencion, 3);
                            string secRet = NormalizarSerie(comp.SecuencialRetencion, 9);

                            string estabFac = NormalizarSerie(comp.EstablecimientoFactura, 3);
                            string ptoFac = NormalizarSerie(comp.PuntoEmisionFactura, 3);
                            string secFac = NormalizarSerie(comp.SecuencialFactura, 9);

                            string tipoCompRetenido = !string.IsNullOrWhiteSpace(comp.TipoComprobanteRetenido) ? comp.TipoComprobanteRetenido.Trim() : "01";
                            if (tipoCompRetenido.Length > 2) tipoCompRetenido = tipoCompRetenido.Substring(0, 2);

                            DateTime fechaRet = comp.FechaEmisionRetencion > DateTime.MinValue ? comp.FechaEmisionRetencion : DateTime.Today;
                            DateTime fechaFac = comp.FechaEmisionFactura > DateTime.MinValue ? comp.FechaEmisionFactura : fechaRet;
                            DateTime fechaPago = comp.FechaPagoEfectiva > DateTime.MinValue ? comp.FechaPagoEfectiva : fechaRet;

                            int anio = comp.PeriodoFiscalAnio > 0 ? comp.PeriodoFiscalAnio : fechaRet.Year;
                            int mes = comp.PeriodoFiscalMes > 0 ? comp.PeriodoFiscalMes : fechaRet.Month;

                            decimal porc = comp.PorcentajeRetencion;
                            if (porc < 0) porc = 0;
                            if (porc > 100) porc = 100;

                            decimal baseImp = comp.BaseImponible >= 0 ? comp.BaseImponible : 0;
                            decimal valRet = comp.ValorRetenidoTotal >= 0 ? comp.ValorRetenidoTotal : 0;
                            if (valRet == 0 && baseImp > 0 && porc > 0)
                                valRet = Math.Round(baseImp * (porc / 100m), 2);

                            decimal compen = comp.ValorCompensado >= 0 ? comp.ValorCompensado : 0;
                            decimal reserv = comp.ValorReservado >= 0 ? comp.ValorReservado : 0;
                            decimal solic = comp.ValorSolicitado >= 0 ? comp.ValorSolicitado : 0;
                            decimal devuel = comp.ValorDevuelto >= 0 ? comp.ValorDevuelto : 0;
                            decimal rechaz = comp.ValorRechazado >= 0 ? comp.ValorRechazado : 0;

                            if (compen + reserv + solic + devuel + rechaz > valRet)
                            {
                                compen = 0; reserv = 0; solic = 0; devuel = 0; rechaz = 0;
                            }

                            string estadoAudit = !string.IsNullOrWhiteSpace(comp.EstadoAuditoria) ? comp.EstadoAuditoria.Trim() : "REGISTRADO";
                            if (estadoAudit.Length > 30) estadoAudit = estadoAudit.Substring(0, 30);

                            string claveAcceso = !string.IsNullOrWhiteSpace(comp.ClaveAccesoSRI) ? comp.ClaveAccesoSRI.Trim() : null;
                            if (claveAcceso != null && claveAcceso.Length != 49) claveAcceso = null;

                            string autFisica = !string.IsNullOrWhiteSpace(comp.NumeroAutorizacionFisica) ? comp.NumeroAutorizacionFisica.Trim() : null;
                            if (autFisica != null && autFisica.Length > 37) autFisica = autFisica.Substring(0, 37);

                            bool esElectronico = comp.EsElectronico;
                            if (!string.IsNullOrEmpty(claveAcceso)) esElectronico = true;

                            int usrId = usuarioId > 0 ? usuarioId : (comp.UsuarioCarga > 0 ? comp.UsuarioCarga : 54);

                            if (!string.IsNullOrEmpty(claveAcceso))
                            {
                                if (clavesEnLote.Contains(claveAcceso))
                                    throw new InvalidOperationException(string.Format("El lote contiene comprobantes duplicados con la clave de acceso {0}.", claveAcceso));
                                clavesEnLote.Add(claveAcceso);

                                int countExistente = db.Database.SqlQuery<int>(
                                    "SELECT COUNT(1) FROM dbo.GTArrastreIvaComprobante WITH (UPDLOCK) WHERE ClaveAccesoSRI = @c",
                                    new SqlParameter("@c", claveAcceso)).FirstOrDefault();
                                if (countExistente > 0)
                                    throw new InvalidOperationException(string.Format("La clave de acceso {0} ya existe registrada en la base de datos.", claveAcceso));
                            }

                            var parametros = new[]
                            {
                                new SqlParameter("@OrdenId", ordenId),
                                new SqlParameter("@ExpedienteDocumentoId", (object)comp.ExpedienteDocumentoId ?? DBNull.Value),
                                new SqlParameter("@RucEmisor", ruc),
                                new SqlParameter("@RazonSocialEmisor", razon),
                                new SqlParameter("@TipoComprobanteRetenido", tipoCompRetenido),
                                new SqlParameter("@EstablecimientoFactura", estabFac),
                                new SqlParameter("@PuntoEmisionFactura", ptoFac),
                                new SqlParameter("@SecuencialFactura", secFac),
                                new SqlParameter("@FechaEmisionFactura", fechaFac),
                                new SqlParameter("@EsElectronico", esElectronico),
                                new SqlParameter("@ClaveAccesoSRI", (object)claveAcceso ?? DBNull.Value),
                                new SqlParameter("@NumeroAutorizacionFisica", (object)autFisica ?? DBNull.Value),
                                new SqlParameter("@EstablecimientoRetencion", estabRet),
                                new SqlParameter("@PuntoEmisionRetencion", ptoRet),
                                new SqlParameter("@SecuencialRetencion", secRet),
                                new SqlParameter("@FechaEmisionRetencion", fechaRet),
                                new SqlParameter("@FechaPagoEfectiva", fechaPago),
                                new SqlParameter("@BaseImponible", baseImp),
                                new SqlParameter("@PorcentajeRetencion", porc),
                                new SqlParameter("@ValorRetenidoTotal", valRet),
                                new SqlParameter("@ValorCompensado", compen),
                                new SqlParameter("@ValorReservado", reserv),
                                new SqlParameter("@ValorSolicitado", solic),
                                new SqlParameter("@ValorDevuelto", devuel),
                                new SqlParameter("@ValorRechazado", rechaz),
                                new SqlParameter("@PeriodoFiscalAnio", anio),
                                new SqlParameter("@PeriodoFiscalMes", mes),
                                new SqlParameter("@EstadoAuditoria", estadoAudit),
                                new SqlParameter("@AlertaCaducidad5Anios", comp.AlertaCaducidad5Anios),
                                new SqlParameter("@HashSha256Documento", (object)comp.HashSha256Documento ?? DBNull.Value),
                                new SqlParameter("@UsuarioCarga", usrId)
                            };

                            int nuevoId = db.Database.SqlQuery<int>(sqlInsertComp, parametros).FirstOrDefault();
                            if (nuevoId <= 0)
                                throw new InvalidOperationException("No se pudo obtener el identificador generado para el comprobante en lote.");

                            comp.Id = nuevoId;
                            comp.OrdenId = ordenId;
                            comp.EstablecimientoRetencion = estabRet;
                            comp.PuntoEmisionRetencion = ptoRet;
                            comp.SecuencialRetencion = secRet;
                            comp.PeriodoFiscalAnio = anio;
                            comp.PeriodoFiscalMes = mes;
                            comp.UsuarioCarga = usrId;

                            db.Database.ExecuteSqlCommand(sqlInsertMov,
                                new SqlParameter("@ComprobanteId", nuevoId),
                                new SqlParameter("@OrdenId", ordenId),
                                new SqlParameter("@UsuarioId", usrId),
                                new SqlParameter("@TipoMovimiento", "INGRESO_ORIGINAL"),
                                new SqlParameter("@MontoMovimiento", valRet),
                                new SqlParameter("@SaldoDisponibleResultante", valRet),
                                new SqlParameter("@EstadoAnterior", "NUEVO"),
                                new SqlParameter("@EstadoNuevo", estadoAudit),
                                new SqlParameter("@TipoDocumentoSustento", esElectronico ? "XML_ELECTRONICO" : "FISICO"),
                                new SqlParameter("@NumeroDocumentoSustento", string.Format("{0}-{1}-{2}", estabRet, ptoRet, secRet)),
                                new SqlParameter("@ExpedienteDocumentoId", (object)comp.ExpedienteDocumentoId ?? DBNull.Value),
                                new SqlParameter("@Observaciones", "Carga masiva transaccional en SQL Server"));

                            idsGenerados.Add(nuevoId);
                        }

                        tx.Commit();
                        return idsGenerados;
                    }
                    catch (Exception exTx)
                    {
                        tx.Rollback();
                        System.Diagnostics.Trace.TraceError("Rollback ejecutado en AgregarComprobantesMasivo: {0}", exTx);
                        throw new ApplicationException("Error en persistencia masiva transaccional de comprobantes: " + exTx.Message, exTx);
                    }
                }
            }
        }

        public bool ActualizarComprobante(int ordenId, ArrastreComprobanteDto comp, int usuarioFuente = 0,
            string estadoEsperado = null, int? revisionEsperada = null)
        {
            if (comp == null || comp.Id <= 0 || ordenId <= 0) return false;

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        ExigirEsquemaFuentes(db);
                        const string sqlUpdate = @"
                            UPDATE dbo.GTArrastreIvaComprobante
                            SET RucEmisor = COALESCE(NULLIF(@RucEmisor, ''), RucEmisor),
                                RazonSocialEmisor = COALESCE(NULLIF(@RazonSocialEmisor, ''), RazonSocialEmisor),
                                EstablecimientoRetencion = COALESCE(NULLIF(@EstablecimientoRetencion, ''), EstablecimientoRetencion),
                                PuntoEmisionRetencion = COALESCE(NULLIF(@PuntoEmisionRetencion, ''), PuntoEmisionRetencion),
                                SecuencialRetencion = COALESCE(NULLIF(@SecuencialRetencion, ''), SecuencialRetencion),
                                FechaEmisionRetencion = COALESCE(@FechaEmisionRetencion, FechaEmisionRetencion),
                                PeriodoFiscalAnio = COALESCE(@PeriodoFiscalAnio, PeriodoFiscalAnio),
                                PeriodoFiscalMes = COALESCE(@PeriodoFiscalMes, PeriodoFiscalMes),
                                BaseImponible = COALESCE(@BaseImponible, BaseImponible),
                                PorcentajeRetencion = COALESCE(@PorcentajeRetencion, PorcentajeRetencion),
                                ClaveAccesoSRI = COALESCE(NULLIF(@ClaveAccesoSRI, ''), ClaveAccesoSRI),
                                EstadoAuditoria = COALESCE(@EstadoAuditoria, EstadoAuditoria),
                                OrigenDato = @OrigenDato, ExisteEnXml = @ExisteEnXml, ExisteEnLevantamientoSri = @ExisteEnLevantamientoSri,
                                ExisteEnPdf = @ExisteEnPdf, ValorRetenidoXml = @ValorRetenidoXml, ValorRetenidoSri = @ValorRetenidoSri,
                                ValorRetenidoPdf = @ValorRetenidoPdf, DiferenciaValorSriVsXml = @DiferenciaValorSriVsXml,
                                ObservacionesAuditoria = @ObservacionesAuditoria, ValorRetenidoTotal = @ValorRetenidoTotal,
                                ValorCompensado = @ValorCompensado,
                                ValorReservado = @ValorReservado,
                                ValorSolicitado = @ValorSolicitado,
                                ValorDevuelto = @ValorDevuelto,
                                ValorRechazado = @ValorRechazado
                            WHERE Id = @Id AND OrdenId = @OrdenId
                              AND (@estadoEsperado IS NULL OR EstadoAuditoria=@estadoEsperado)
                              AND (@revisionEsperada IS NULL OR ISNULL((SELECT TOP (1) m.Id
                                  FROM dbo.GTArrastreIvaMovimientoComprobante m WHERE m.ComprobanteId=@Id AND m.OrdenId=@OrdenId
                                  AND m.TipoMovimiento='CONCILIACION' ORDER BY m.FechaMovimiento DESC,m.Id DESC),0)=@revisionEsperada)";

                        var parametros = new List<SqlParameter>(ParametrosFuentes(comp)) {
                            new SqlParameter("@RucEmisor", !string.IsNullOrWhiteSpace(comp.RucEmisor) ? comp.RucEmisor.Trim() : (object)DBNull.Value),
                            new SqlParameter("@RazonSocialEmisor", !string.IsNullOrWhiteSpace(comp.RazonSocialEmisor) ? comp.RazonSocialEmisor.Trim() : (object)DBNull.Value),
                            new SqlParameter("@EstablecimientoRetencion", !string.IsNullOrWhiteSpace(comp.EstablecimientoRetencion) ? NormalizarSerie(comp.EstablecimientoRetencion, 3) : (object)DBNull.Value),
                            new SqlParameter("@PuntoEmisionRetencion", !string.IsNullOrWhiteSpace(comp.PuntoEmisionRetencion) ? NormalizarSerie(comp.PuntoEmisionRetencion, 3) : (object)DBNull.Value),
                            new SqlParameter("@SecuencialRetencion", !string.IsNullOrWhiteSpace(comp.SecuencialRetencion) ? NormalizarSerie(comp.SecuencialRetencion, 9) : (object)DBNull.Value),
                            new SqlParameter("@FechaEmisionRetencion", comp.FechaEmisionRetencion > DateTime.MinValue ? comp.FechaEmisionRetencion : (object)DBNull.Value),
                            new SqlParameter("@PeriodoFiscalAnio", comp.PeriodoFiscalAnio > 0 ? comp.PeriodoFiscalAnio : (object)DBNull.Value),
                            new SqlParameter("@PeriodoFiscalMes", comp.PeriodoFiscalMes > 0 ? comp.PeriodoFiscalMes : (object)DBNull.Value),
                            new SqlParameter("@BaseImponible", comp.BaseImponible > 0 ? comp.BaseImponible : (object)DBNull.Value),
                            new SqlParameter("@PorcentajeRetencion", comp.PorcentajeRetencion > 0 ? comp.PorcentajeRetencion : (object)DBNull.Value),
                            new SqlParameter("@ClaveAccesoSRI", !string.IsNullOrWhiteSpace(comp.ClaveAccesoSRI) ? comp.ClaveAccesoSRI.Trim() : (object)DBNull.Value),
                            new SqlParameter("@estadoEsperado", (object)estadoEsperado ?? DBNull.Value),
                            new SqlParameter("@revisionEsperada", (object)revisionEsperada ?? DBNull.Value),
                            new SqlParameter("@ValorRetenidoTotal", comp.ValorRetenidoTotal),
                            new SqlParameter("@EstadoAuditoria", !string.IsNullOrWhiteSpace(comp.EstadoAuditoria) ? comp.EstadoAuditoria.Trim() : (object)DBNull.Value),
                            new SqlParameter("@ValorCompensado", comp.ValorCompensado >= 0 ? comp.ValorCompensado : 0m),
                            new SqlParameter("@ValorReservado", comp.ValorReservado >= 0 ? comp.ValorReservado : 0m),
                            new SqlParameter("@ValorSolicitado", comp.ValorSolicitado >= 0 ? comp.ValorSolicitado : 0m),
                            new SqlParameter("@ValorDevuelto", comp.ValorDevuelto >= 0 ? comp.ValorDevuelto : 0m),
                            new SqlParameter("@ValorRechazado", comp.ValorRechazado >= 0 ? comp.ValorRechazado : 0m),
                            new SqlParameter("@Id", comp.Id),
                            new SqlParameter("@OrdenId", ordenId) };
                        int filas = db.Database.ExecuteSqlCommand(sqlUpdate, parametros.ToArray());
                        if (filas > 0 && usuarioFuente > 0)
                            RegistrarCotejo(db, ordenId, comp.Id, comp.EstadoConciliacion, comp.ObservacionConciliacion, usuarioFuente, comp.ConciliacionValidadaManualmente);
                        tx.Commit();
                        return filas > 0;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Error en ActualizarComprobante SQL: {0}", ex.Message);
                    throw new ApplicationException("Error al actualizar comprobante en SQL Server: " + ex.Message, ex);
                }
            }
            return false;
        }

        public List<ArrastreMovimientoDto> ObtenerMovimientos(int ordenId)
        {
            if (ordenId <= 0) return new List<ArrastreMovimientoDto>();

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        return db.Database.SqlQuery<ArrastreMovimientoDto>(@"
                            SELECT * FROM dbo.GTArrastreIvaMovimientoComprobante WITH (NOLOCK)
                            WHERE OrdenId = @ordenId
                            ORDER BY FechaMovimiento DESC",
                            new SqlParameter("@ordenId", ordenId)).ToList();
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura BD GTArrastreIvaMovimientoComprobante: {0}", ex.Message);
                }
            }

            return new List<ArrastreMovimientoDto>();
        }

        #endregion

        public List<ArrastreCuentaMayorDto> ObtenerMayores(int ordenId)
        {
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var lista = db.Database.SqlQuery<ArrastreCuentaMayorDto>(@"
                            SELECT Id, OrdenId, Anio, Mes, TipoMayor, CodigoCuenta, NombreCuenta,
                                   SaldoInicial, Debitos, Creditos, SaldoFinal, ArchivoOrigen,
                                   FechaCarga, UsuarioCarga
                            FROM dbo.GTArrastreIvaMayor WITH (NOLOCK)
                            WHERE OrdenId = @ordenId
                            ORDER BY Anio, Mes, TipoMayor",
                            new SqlParameter("@ordenId", ordenId)).ToList();
                        if (lista.Count > 0)
                        {
                            EnriquecerObservacionesDesdeMovimientos(ordenId, lista);
                            CacheMayoresPorOrden[ordenId] = lista;
                            return lista;
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura BD GTArrastreIvaMayor: {0}", ex.Message);
                }
            }

            List<ArrastreCuentaMayorDto> cached;
            if (CacheMayoresPorOrden.TryGetValue(ordenId, out cached))
                return cached;

            return new List<ArrastreCuentaMayorDto>();
        }

        public void AgregarMayor(int ordenId, ArrastreCuentaMayorDto mayor, int usuarioId)
        {
            if (mayor == null) return;
            mayor.OrdenId = ordenId;
            mayor.UsuarioCarga = usuarioId;

            var lista = CacheMayoresPorOrden.GetOrAdd(ordenId, k => new List<ArrastreCuentaMayorDto>());
            // Si ya existe para el mismo período, tipo y cuenta, reemplazarlo
            var existente = lista.FirstOrDefault(m => m.Anio == mayor.Anio && m.Mes == mayor.Mes &&
                string.Equals(m.TipoMayor, mayor.TipoMayor, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(m.CodigoCuenta, mayor.CodigoCuenta, StringComparison.OrdinalIgnoreCase));

            if (existente != null)
            {
                existente.SaldoInicial = mayor.SaldoInicial;
                existente.Debitos = mayor.Debitos;
                existente.Creditos = mayor.Creditos;
                existente.SaldoFinal = mayor.SaldoFinal;
                existente.NombreCuenta = mayor.NombreCuenta;
                existente.ArchivoOrigen = mayor.ArchivoOrigen;
                existente.FechaCarga = DateTime.Now;
            }
            else
            {
                mayor.Id = lista.Count + 1;
                lista.Add(mayor);
            }

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        db.Database.ExecuteSqlCommand(@"
                            IF EXISTS (SELECT 1 FROM dbo.GTArrastreIvaMayor WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND TipoMayor = @tipo AND CodigoCuenta = @cod)
                            BEGIN
                                UPDATE dbo.GTArrastreIvaMayor
                                SET NombreCuenta = @nom,
                                    SaldoInicial = @saldoIni,
                                    Debitos = @deb,
                                    Creditos = @cred,
                                    SaldoFinal = @saldoFin,
                                    ArchivoOrigen = @archivo,
                                    FechaCarga = GETDATE(),
                                    UsuarioCarga = @usr
                                WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND TipoMayor = @tipo AND CodigoCuenta = @cod
                            END
                            ELSE
                            BEGIN
                                INSERT INTO dbo.GTArrastreIvaMayor (
                                    OrdenId, Anio, Mes, TipoMayor, CodigoCuenta, NombreCuenta,
                                    SaldoInicial, Debitos, Creditos, SaldoFinal, ArchivoOrigen,
                                    FechaCarga, UsuarioCarga
                                ) VALUES (
                                    @ordenId, @anio, @mes, @tipo, @cod, @nom,
                                    @saldoIni, @deb, @cred, @saldoFin, @archivo,
                                    GETDATE(), @usr
                                )
                            END",
                            new SqlParameter("@ordenId", ordenId),
                            new SqlParameter("@anio", mayor.Anio),
                            new SqlParameter("@mes", mayor.Mes),
                            new SqlParameter("@tipo", mayor.TipoMayor ?? ""),
                            new SqlParameter("@cod", mayor.CodigoCuenta ?? ""),
                            new SqlParameter("@nom", mayor.NombreCuenta ?? ""),
                            new SqlParameter("@saldoIni", mayor.SaldoInicial),
                            new SqlParameter("@deb", mayor.Debitos),
                            new SqlParameter("@cred", mayor.Creditos),
                            new SqlParameter("@saldoFin", mayor.SaldoFinal),
                            new SqlParameter("@archivo", (object)mayor.ArchivoOrigen ?? DBNull.Value),
                            new SqlParameter("@usr", usuarioId));
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo escritura BD GTArrastreIvaMayor: {0}", ex.Message);
                }
            }
        }

        public void GuardarMayores(int ordenId, List<ArrastreCuentaMayorDto> mayores, int usuarioId)
        {
            if (mayores == null || mayores.Count == 0 || ordenId <= 0) return;

            if (TablasDisponiblesEnBd())
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            const string sqlUpsert = @"
                                IF EXISTS (SELECT 1 FROM dbo.GTArrastreIvaMayor WITH (UPDLOCK, HOLDLOCK) 
                                           WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND TipoMayor = @tipo AND CodigoCuenta = @cod)
                                BEGIN
                                    UPDATE dbo.GTArrastreIvaMayor
                                    SET NombreCuenta = @nom,
                                        SaldoInicial = @saldoIni,
                                        Debitos = @deb,
                                        Creditos = @cred,
                                        SaldoFinal = @saldoFin,
                                        ArchivoOrigen = @archivo,
                                        FechaCarga = GETDATE(),
                                        UsuarioCarga = @usr
                                    WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND TipoMayor = @tipo AND CodigoCuenta = @cod
                                END
                                ELSE
                                BEGIN
                                    INSERT INTO dbo.GTArrastreIvaMayor (
                                        OrdenId, Anio, Mes, TipoMayor, CodigoCuenta, NombreCuenta,
                                        SaldoInicial, Debitos, Creditos, SaldoFinal, ArchivoOrigen,
                                        FechaCarga, UsuarioCarga
                                    ) VALUES (
                                        @ordenId, @anio, @mes, @tipo, @cod, @nom,
                                        @saldoIni, @deb, @cred, @saldoFin, @archivo,
                                        GETDATE(), @usr
                                    )
                                END";

                            foreach (var mayor in mayores)
                            {
                                if (mayor == null) continue;
                                db.Database.ExecuteSqlCommand(sqlUpsert,
                                    new SqlParameter("@ordenId", ordenId),
                                    new SqlParameter("@anio", mayor.Anio),
                                    new SqlParameter("@mes", mayor.Mes),
                                    new SqlParameter("@tipo", mayor.TipoMayor ?? ""),
                                    new SqlParameter("@cod", mayor.CodigoCuenta ?? ""),
                                    new SqlParameter("@nom", mayor.NombreCuenta ?? ""),
                                    new SqlParameter("@saldoIni", mayor.SaldoInicial),
                                    new SqlParameter("@deb", mayor.Debitos),
                                    new SqlParameter("@cred", mayor.Creditos),
                                    new SqlParameter("@saldoFin", mayor.SaldoFinal),
                                    new SqlParameter("@archivo", (object)mayor.ArchivoOrigen ?? DBNull.Value),
                                    new SqlParameter("@usr", usuarioId));
                            }

                            tx.Commit();
                            var listCache = CacheMayoresPorOrden.GetOrAdd(ordenId, k => new List<ArrastreCuentaMayorDto>());
                            foreach (var mayor in mayores)
                            {
                                if (mayor == null) continue;
                                var ex = listCache.FirstOrDefault(m => m.Anio == mayor.Anio && m.Mes == mayor.Mes &&
                                    string.Equals(m.TipoMayor, mayor.TipoMayor, StringComparison.OrdinalIgnoreCase) &&
                                    string.Equals(m.CodigoCuenta, mayor.CodigoCuenta, StringComparison.OrdinalIgnoreCase));
                                if (ex != null)
                                {
                                    ex.SaldoInicial = mayor.SaldoInicial;
                                    ex.Debitos = mayor.Debitos;
                                    ex.Creditos = mayor.Creditos;
                                    ex.SaldoFinal = mayor.SaldoFinal;
                                    ex.NombreCuenta = mayor.NombreCuenta;
                                    ex.ArchivoOrigen = mayor.ArchivoOrigen;
                                    ex.Observaciones = mayor.Observaciones;
                                    ex.FechaCarga = DateTime.Now;
                                }
                                else
                                {
                                    mayor.Id = listCache.Count + 1;
                                    listCache.Add(mayor);
                                }
                            }
                        }
                        catch (Exception exTx)
                        {
                            tx.Rollback();
                            System.Diagnostics.Trace.TraceError("Rollback ejecutado en GuardarMayores: {0}", exTx);
                            throw new ApplicationException("Error al guardar mayores contables masivamente: " + exTx.Message, exTx);
                        }
                    }
                }
            }
        }

        private void EnriquecerObservacionesDesdeMovimientos(int ordenId, List<ArrastreCuentaMayorDto> mayores)
        {
            if (mayores == null || mayores.Count == 0) return;
            var movs = ObtenerMovimientosMayor(ordenId);
            if (movs == null || movs.Count == 0) return;

            var porGrupo = movs
                .GroupBy(m => string.Format("{0}|{1}|{2}", (m.CodigoCuenta ?? "S/C").Trim().ToUpperInvariant(), m.Anio, m.Mes))
                .ToDictionary(g => g.Key, g => g.ToList());

            foreach (var cta in mayores)
            {
                string key = string.Format("{0}|{1}|{2}", (cta.CodigoCuenta ?? "S/C").Trim().ToUpperInvariant(), cta.Anio, cta.Mes);
                List<ArrastreMayorMovimientoClasificadoDto> grp;
                if (!porGrupo.TryGetValue(key, out grp) || grp.Count == 0) continue;

                var validos = grp.Where(x => string.Equals(x.EstadoRevision, "VALIDO", StringComparison.OrdinalIgnoreCase)).ToList();
                int cntDup = grp.Count(x => string.Equals(x.EstadoRevision, "DUPLICADO_OMITIDO", StringComparison.OrdinalIgnoreCase));
                int cntRev = grp.Count(x => string.Equals(x.EstadoRevision, "REVISION_CONFLICTO", StringComparison.OrdinalIgnoreCase));
                var consolidado = ArrastreIvaExtractorService.ConsolidarMovimientosMesCuenta(
                    ordenId, cta.Anio, cta.Mes, cta.CodigoCuenta, cta.NombreCuenta, cta.TipoMayor,
                    cta.ArchivoOrigen, cta.UsuarioCarga, validos, false, true, cntDup, cntRev);
                cta.Observaciones = consolidado.Observaciones;
                if (!string.IsNullOrWhiteSpace(consolidado.ArchivoOrigen))
                    cta.ArchivoOrigen = consolidado.ArchivoOrigen;
            }
        }

        public List<ArrastreMayorMovimientoClasificadoDto> ObtenerMovimientosMayor(int ordenId)
        {
            if (ordenId <= 0) return new List<ArrastreMayorMovimientoClasificadoDto>();

            if (TablaMovimientosMayorDisponibleEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var lista = db.Database.SqlQuery<ArrastreMayorMovimientoClasificadoDto>(@"
                            SELECT Id, OrdenId, Anio, Mes, TipoMayor, CodigoCuenta, NombreCuenta,
                                   FechaMovimiento AS Fecha, Asiento, Referencia,
                                   Descripcion AS Concepto, Clasificacion, Debito, Credito,
                                   SaldoPosterior, IncluidoEnRetencionesIva, Motivo,
                                   EstadoRevision, ArchivoOrigen, HashMovimiento
                            FROM dbo.GTArrastreIvaMayorMovimiento WITH (NOLOCK)
                            WHERE OrdenId = @ordenId
                            ORDER BY CodigoCuenta, Anio, Mes, FechaMovimiento, Id",
                            new SqlParameter("@ordenId", ordenId)).ToList();

                        CacheMovimientosMayorPorOrden[ordenId] = lista;
                        return lista;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura BD GTArrastreIvaMayorMovimiento: {0}", ex.Message);
                }
            }

            List<ArrastreMayorMovimientoClasificadoDto> cached;
            if (CacheMovimientosMayorPorOrden.TryGetValue(ordenId, out cached))
                return cached;

            return new List<ArrastreMayorMovimientoClasificadoDto>();
        }

        /// <summary>
        /// Incorpora movimientos contables de manera acumulativa por orden, cuenta, año y mes,
        /// detectando duplicados por archivo y asiento sin sobrescribir cargas previas válidas.
        /// </summary>
        public ArrastreMayorIncorporacionResultadoDto IncorporarMovimientosMayor(
            int ordenId,
            List<ArrastreMayorMovimientoClasificadoDto> nuevosMovimientos,
            bool esAuxiliarRetenciones,
            bool tieneColumnaSaldo,
            int usuarioId)
        {
            var res = new ArrastreMayorIncorporacionResultadoDto();
            if (ordenId <= 0 || nuevosMovimientos == null || nuevosMovimientos.Count == 0)
                return res;

            var existentes = ObtenerMovimientosMayor(ordenId) ?? new List<ArrastreMayorMovimientoClasificadoDto>();

            // Conteo de ocurrencias previas por (CodigoCuenta|ArchivoOrigen|HashMovimiento) para detectar recarga exacta del mismo archivo
            var conteoPrevioMismoArchivo = existentes
                .GroupBy(e => string.Format("{0}|{1}|{2}",
                    (e.CodigoCuenta ?? "S/C").Trim().ToUpperInvariant(),
                    (e.ArchivoOrigen ?? "").Trim().ToUpperInvariant(),
                    e.HashMovimiento ?? ""))
                .ToDictionary(g => g.Key, g => g.Count());
            var consumoMismoArchivo = new Dictionary<string, int>();

            // Movimientos previos por cuenta provenientes de archivos distintos
            var previosPorCuenta = existentes
                .Where(e => !string.Equals(e.EstadoRevision, "DUPLICADO_OMITIDO", StringComparison.OrdinalIgnoreCase))
                .GroupBy(e => (e.CodigoCuenta ?? "S/C").Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.ToList());

            var paraInsertar = new List<ArrastreMayorMovimientoClasificadoDto>();
            var periodosTocados = new HashSet<string>();

            foreach (var raw in nuevosMovimientos)
            {
                if (raw == null || raw.Fecha == DateTime.MinValue) continue;

                string codCta = string.IsNullOrWhiteSpace(raw.CodigoCuenta) ? "S/C" : raw.CodigoCuenta.Trim();
                string codKey = codCta.ToUpperInvariant();
                string nomCta = raw.NombreCuenta ?? "";
                string tipoMayor = raw.TipoMayor ?? "";
                string archivo = (raw.ArchivoOrigen ?? "").Trim();
                string asiento = (raw.Asiento ?? "").Trim();
                string referencia = (raw.Referencia ?? "").Trim();
                string concepto = raw.Concepto ?? "";
                int anio = raw.Fecha.Year;
                int mes = raw.Fecha.Month;

                string hash = !string.IsNullOrWhiteSpace(raw.HashMovimiento)
                    ? raw.HashMovimiento
                    : ArrastreIvaExtractorService.CalcularHashMovimientoMayor(
                        codCta, raw.Fecha, asiento, referencia, concepto, raw.Debito, raw.Credito);

                // 1. Verificar recarga del mismo archivo (respetando multiplicidad de filas idénticas dentro de una misma carga)
                string keyMismoArch = string.Format("{0}|{1}|{2}", codKey, archivo.ToUpperInvariant(), hash);
                int prevCount;
                if (conteoPrevioMismoArchivo.TryGetValue(keyMismoArch, out prevCount) && prevCount > 0)
                {
                    int yaConsumido = 0;
                    consumoMismoArchivo.TryGetValue(keyMismoArch, out yaConsumido);
                    if (yaConsumido < prevCount)
                    {
                        consumoMismoArchivo[keyMismoArch] = yaConsumido + 1;
                        res.OmitidosDuplicadoArchivo++;
                        continue; // No insertar duplicado al volver a cargar exactamente el mismo archivo
                    }
                }

                string estadoRevision = "VALIDO";
                string motivoFinal = raw.Motivo ?? "";

                // 2. Verificar coincidencia o conflicto contra otros archivos de la misma cuenta
                List<ArrastreMayorMovimientoClasificadoDto> previosCuenta;
                if (previosPorCuenta.TryGetValue(codKey, out previosCuenta))
                {
                    var otrosArchivos = previosCuenta
                        .Where(ex => !string.Equals((ex.ArchivoOrigen ?? "").Trim(), archivo, StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    if (raw.Clasificacion == "SALDO_INICIAL")
                    {
                        var exIni = otrosArchivos.FirstOrDefault(ex => ex.Anio == anio && ex.Mes == mes && ex.Clasificacion == "SALDO_INICIAL");
                        if (exIni != null)
                        {
                            if (Math.Abs(exIni.SaldoPosterior - raw.SaldoPosterior) <= 0.01m)
                            {
                                estadoRevision = "DUPLICADO_OMITIDO";
                                motivoFinal = string.Format("Saldo inicial ya incorporado desde '{0}'; omitido para no duplicar.", exIni.ArchivoOrigen);
                                res.OmitidosDuplicadoAsiento++;
                            }
                            else
                            {
                                estadoRevision = "REVISION_CONFLICTO";
                                motivoFinal = string.Format("Conflicto en saldo inicial: '{0}' (${1:N2}) vs '{2}' (${3:N2}).", exIni.ArchivoOrigen, exIni.SaldoPosterior, archivo, raw.SaldoPosterior);
                                res.EnviadosRevision++;
                                res.DetallesRevision.Add(string.Format("{0:D2}/{1} [{2}]: {3}", mes, anio, codCta, motivoFinal));
                            }
                        }
                    }
                    else if (raw.Clasificacion == "LIQUIDACION_MENSUAL")
                    {
                        var exLiq = otrosArchivos.FirstOrDefault(ex => ex.Anio == anio && ex.Mes == mes && ex.Clasificacion == "LIQUIDACION_MENSUAL");
                        if (exLiq != null)
                        {
                            if (Math.Abs(exLiq.Debito - raw.Debito) <= 0.01m && Math.Abs(exLiq.Credito - raw.Credito) <= 0.01m)
                            {
                                estadoRevision = "DUPLICADO_OMITIDO";
                                motivoFinal = string.Format("Liquidación mensual idéntica ya registrada en '{0}'.", exLiq.ArchivoOrigen);
                                res.OmitidosDuplicadoAsiento++;
                            }
                            else
                            {
                                estadoRevision = "REVISION_CONFLICTO";
                                motivoFinal = string.Format("Conflicto en liquidación mensual: '{0}' (D=${1:N2}/H=${2:N2}) vs '{3}' (D=${4:N2}/H=${5:N2}).",
                                    exLiq.ArchivoOrigen, exLiq.Debito, exLiq.Credito, archivo, raw.Debito, raw.Credito);
                                res.EnviadosRevision++;
                                res.DetallesRevision.Add(string.Format("{0:D2}/{1} [{2}]: {3}", mes, anio, codCta, motivoFinal));
                            }
                        }
                    }
                    else
                    {
                        ArrastreMayorMovimientoClasificadoDto exMismoAsiento = !string.IsNullOrEmpty(asiento)
                            ? otrosArchivos.FirstOrDefault(ex =>
                                ex.Fecha.Date == raw.Fecha.Date &&
                                string.Equals((ex.Asiento ?? "").Trim(), asiento, StringComparison.OrdinalIgnoreCase))
                            : null;

                        if (exMismoAsiento != null)
                        {
                            if (string.Equals(exMismoAsiento.HashMovimiento, hash, StringComparison.OrdinalIgnoreCase))
                            {
                                estadoRevision = "DUPLICADO_OMITIDO";
                                motivoFinal = string.Format("Mismo asiento contable '{0}' ya incorporado desde '{1}'; no sumado dos veces.", asiento, exMismoAsiento.ArchivoOrigen);
                                res.OmitidosDuplicadoAsiento++;
                            }
                            else
                            {
                                estadoRevision = "REVISION_CONFLICTO";
                                motivoFinal = string.Format("Asiento '{0}' del {1:dd/MM/yyyy} difiere entre '{2}' (D=${3:N2}/H=${4:N2}) y '{5}' (D=${6:N2}/H=${7:N2}).",
                                    asiento, raw.Fecha, exMismoAsiento.ArchivoOrigen, exMismoAsiento.Debito, exMismoAsiento.Credito, archivo, raw.Debito, raw.Credito);
                                res.EnviadosRevision++;
                                res.DetallesRevision.Add(string.Format("{0:D2}/{1} [{2}]: {3}", mes, anio, codCta, motivoFinal));
                            }
                        }
                        else if (!string.IsNullOrEmpty(referencia) || !string.IsNullOrEmpty(concepto.Trim()))
                        {
                            // Sin asiento coincidente: solo es duplicado si coinciden cuenta + fecha + referencia + descripción + debe/haber (nunca solo por importe)
                            var exHuella = otrosArchivos.FirstOrDefault(ex =>
                                string.Equals(ex.HashMovimiento, hash, StringComparison.OrdinalIgnoreCase));
                            if (exHuella != null)
                            {
                                estadoRevision = "DUPLICADO_OMITIDO";
                                motivoFinal = string.Format("Movimiento coincidente en cuenta, fecha, referencia, descripción e importe ya cargado en '{0}'.", exHuella.ArchivoOrigen);
                                res.OmitidosDuplicadoAsiento++;
                            }
                        }
                    }
                }

                var reclass = ArrastreIvaExtractorService.ClasificarMovimientoMayor(
                    codCta,
                    tipoMayor,
                    concepto,
                    raw.Debito,
                    raw.Credito,
                    raw.SaldoPosterior,
                    string.Equals(raw.Clasificacion, "SALDO_INICIAL", StringComparison.OrdinalIgnoreCase));
                string clasifFinal = !string.IsNullOrWhiteSpace(reclass.Clasificacion) ? reclass.Clasificacion : (raw.Clasificacion ?? "NO_IDENTIFICADO");
                bool inclRetFinal = string.IsNullOrWhiteSpace(reclass.Clasificacion) ? raw.IncluidoEnRetencionesIva : reclass.IncluidoEnRetencionesIva;
                if (estadoRevision == "VALIDO" && !string.Equals(clasifFinal, raw.Clasificacion, StringComparison.OrdinalIgnoreCase) && !string.IsNullOrWhiteSpace(reclass.Motivo))
                {
                    motivoFinal = reclass.Motivo;
                }

                var copia = new ArrastreMayorMovimientoClasificadoDto
                {
                    OrdenId = ordenId,
                    Anio = anio,
                    Mes = mes,
                    TipoMayor = tipoMayor,
                    CodigoCuenta = codCta,
                    NombreCuenta = nomCta,
                    Fecha = raw.Fecha.Date,
                    Asiento = asiento,
                    Referencia = referencia,
                    Concepto = concepto.Length > 400 ? concepto.Substring(0, 400) : concepto,
                    Clasificacion = clasifFinal,
                    Debito = raw.Debito,
                    Credito = raw.Credito,
                    SaldoPosterior = raw.SaldoPosterior,
                    IncluidoEnRetencionesIva = inclRetFinal,
                    Motivo = motivoFinal.Length > 400 ? motivoFinal.Substring(0, 400) : motivoFinal,
                    EstadoRevision = estadoRevision,
                    ArchivoOrigen = archivo.Length > 250 ? archivo.Substring(0, 250) : archivo,
                    HashMovimiento = hash
                };

                paraInsertar.Add(copia);
                if (estadoRevision == "VALIDO")
                    res.Incorporados++;

                periodosTocados.Add(string.Format("{0}|{1}|{2}", codKey, anio, mes));
            }

            if (paraInsertar.Count == 0 && periodosTocados.Count == 0)
                return res;

            var todosMovimientosOrden = new List<ArrastreMayorMovimientoClasificadoDto>(existentes);
            todosMovimientosOrden.AddRange(paraInsertar);

            // Reconstruir resúmenes consolidados únicamente para las combinaciones (Cuenta, Año, Mes) tocadas
            var consolidadosTocados = new List<ArrastreCuentaMayorDto>();
            foreach (var pKey in periodosTocados)
            {
                string[] parts = pKey.Split('|');
                string codKey = parts[0];
                int anio = int.Parse(parts[1]);
                int mes = int.Parse(parts[2]);

                var movsPeriodo = todosMovimientosOrden
                    .Where(x => string.Equals((x.CodigoCuenta ?? "S/C").Trim().ToUpperInvariant(), codKey, StringComparison.OrdinalIgnoreCase) &&
                                x.Anio == anio && x.Mes == mes)
                    .ToList();

                var validosPeriodo = movsPeriodo
                    .Where(x => string.Equals(x.EstadoRevision, "VALIDO", StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (validosPeriodo.Count == 0) continue;

                var refMeta = validosPeriodo.LastOrDefault(x => !string.IsNullOrWhiteSpace(x.NombreCuenta) && !string.Equals(x.NombreCuenta, "PDF Digital", StringComparison.OrdinalIgnoreCase))
                    ?? validosPeriodo.Last();
                var archivosPeriodo = validosPeriodo
                    .Select(x => (x.ArchivoOrigen ?? "").Trim())
                    .Where(x => !string.IsNullOrEmpty(x))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                string archivoConsolidado = archivosPeriodo.Count > 0 ? string.Join(" | ", archivosPeriodo) : (refMeta.ArchivoOrigen ?? "");
                if (archivoConsolidado.Length > 240)
                    archivoConsolidado = archivoConsolidado.Substring(0, 237) + "...";
                int cntDup = movsPeriodo.Count(x => string.Equals(x.EstadoRevision, "DUPLICADO_OMITIDO", StringComparison.OrdinalIgnoreCase));
                int cntRev = movsPeriodo.Count(x => string.Equals(x.EstadoRevision, "REVISION_CONFLICTO", StringComparison.OrdinalIgnoreCase));

                consolidadosTocados.Add(ArrastreIvaExtractorService.ConsolidarMovimientosMesCuenta(
                    ordenId, anio, mes, refMeta.CodigoCuenta, refMeta.NombreCuenta, refMeta.TipoMayor,
                    archivoConsolidado, usuarioId, validosPeriodo, esAuxiliarRetenciones, tieneColumnaSaldo,
                    cntDup, cntRev));
            }
            res.PeriodosConsolidados = consolidadosTocados.Count;

            if (TablasDisponiblesEnBd() && TablaMovimientosMayorDisponibleEnBd())
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    using (var tx = db.Database.BeginTransaction())
                    {
                        try
                        {
                            const string sqlInsertMov = @"
                                INSERT INTO dbo.GTArrastreIvaMayorMovimiento (
                                    OrdenId, Anio, Mes, TipoMayor, CodigoCuenta, NombreCuenta,
                                    FechaMovimiento, Asiento, Referencia, Descripcion,
                                    Debito, Credito, SaldoPosterior, Clasificacion, IncluidoEnRetencionesIva,
                                    Motivo, EstadoRevision, ArchivoOrigen, HashMovimiento, FechaCarga, UsuarioCarga
                                ) VALUES (
                                    @ordenId, @anio, @mes, @tipo, @cod, @nom,
                                    @fecha, @asiento, @ref, @desc,
                                    @deb, @cred, @saldo, @clasif, @inclRet,
                                    @motivo, @estadoRev, @archivo, @hash, GETDATE(), @usr
                                )";

                            foreach (var mv in paraInsertar)
                            {
                                db.Database.ExecuteSqlCommand(sqlInsertMov,
                                    new SqlParameter("@ordenId", ordenId),
                                    new SqlParameter("@anio", mv.Anio),
                                    new SqlParameter("@mes", mv.Mes),
                                    new SqlParameter("@tipo", mv.TipoMayor ?? ""),
                                    new SqlParameter("@cod", mv.CodigoCuenta ?? "S/C"),
                                    new SqlParameter("@nom", mv.NombreCuenta ?? ""),
                                    new SqlParameter("@fecha", mv.Fecha.Date),
                                    new SqlParameter("@asiento", string.IsNullOrEmpty(mv.Asiento) ? (object)DBNull.Value : mv.Asiento),
                                    new SqlParameter("@ref", string.IsNullOrEmpty(mv.Referencia) ? (object)DBNull.Value : mv.Referencia),
                                    new SqlParameter("@desc", string.IsNullOrEmpty(mv.Concepto) ? (object)DBNull.Value : mv.Concepto),
                                    new SqlParameter("@deb", mv.Debito),
                                    new SqlParameter("@cred", mv.Credito),
                                    new SqlParameter("@saldo", mv.SaldoPosterior),
                                    new SqlParameter("@clasif", mv.Clasificacion ?? "NO_IDENTIFICADO"),
                                    new SqlParameter("@inclRet", mv.IncluidoEnRetencionesIva),
                                    new SqlParameter("@motivo", string.IsNullOrEmpty(mv.Motivo) ? (object)DBNull.Value : mv.Motivo),
                                    new SqlParameter("@estadoRev", mv.EstadoRevision ?? "VALIDO"),
                                    new SqlParameter("@archivo", mv.ArchivoOrigen ?? ""),
                                    new SqlParameter("@hash", mv.HashMovimiento ?? ""),
                                    new SqlParameter("@usr", usuarioId));
                            }

                            const string sqlUpsertConsolidado = @"
                                IF EXISTS (SELECT 1 FROM dbo.GTArrastreIvaMayor WITH (UPDLOCK, HOLDLOCK)
                                           WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND TipoMayor = @tipo AND CodigoCuenta = @cod)
                                BEGIN
                                    UPDATE dbo.GTArrastreIvaMayor
                                    SET NombreCuenta = @nom,
                                        SaldoInicial = @saldoIni,
                                        Debitos = @deb,
                                        Creditos = @cred,
                                        SaldoFinal = @saldoFin,
                                        ArchivoOrigen = @archivo,
                                        FechaCarga = GETDATE(),
                                        UsuarioCarga = @usr
                                    WHERE OrdenId = @ordenId AND Anio = @anio AND Mes = @mes AND TipoMayor = @tipo AND CodigoCuenta = @cod
                                END
                                ELSE
                                BEGIN
                                    INSERT INTO dbo.GTArrastreIvaMayor (
                                        OrdenId, Anio, Mes, TipoMayor, CodigoCuenta, NombreCuenta,
                                        SaldoInicial, Debitos, Creditos, SaldoFinal, ArchivoOrigen,
                                        FechaCarga, UsuarioCarga
                                    ) VALUES (
                                        @ordenId, @anio, @mes, @tipo, @cod, @nom,
                                        @saldoIni, @deb, @cred, @saldoFin, @archivo,
                                        GETDATE(), @usr
                                    )
                                END";

                            foreach (var mayor in consolidadosTocados)
                            {
                                db.Database.ExecuteSqlCommand(sqlUpsertConsolidado,
                                    new SqlParameter("@ordenId", ordenId),
                                    new SqlParameter("@anio", mayor.Anio),
                                    new SqlParameter("@mes", mayor.Mes),
                                    new SqlParameter("@tipo", mayor.TipoMayor ?? ""),
                                    new SqlParameter("@cod", mayor.CodigoCuenta ?? "S/C"),
                                    new SqlParameter("@nom", mayor.NombreCuenta ?? ""),
                                    new SqlParameter("@saldoIni", mayor.SaldoInicial),
                                    new SqlParameter("@deb", mayor.Debitos),
                                    new SqlParameter("@cred", mayor.Creditos),
                                    new SqlParameter("@saldoFin", mayor.SaldoFinal),
                                    new SqlParameter("@archivo", (object)mayor.ArchivoOrigen ?? DBNull.Value),
                                    new SqlParameter("@usr", usuarioId));
                            }

                            tx.Commit();
                        }
                        catch (Exception exTx)
                        {
                            tx.Rollback();
                            System.Diagnostics.Trace.TraceError("Rollback en IncorporarMovimientosMayor: {0}", exTx);
                            throw new ApplicationException("Error al incorporar movimientos acumulativos de mayores contables: " + exTx.Message, exTx);
                        }
                    }
                }
            }

            CacheMovimientosMayorPorOrden[ordenId] = todosMovimientosOrden;
            var cacheMayores = CacheMayoresPorOrden.GetOrAdd(ordenId, k => new List<ArrastreCuentaMayorDto>());
            foreach (var c in consolidadosTocados)
            {
                var ex = cacheMayores.FirstOrDefault(m => m.Anio == c.Anio && m.Mes == c.Mes &&
                    string.Equals(m.TipoMayor, c.TipoMayor, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(m.CodigoCuenta, c.CodigoCuenta, StringComparison.OrdinalIgnoreCase));
                if (ex != null)
                {
                    ex.NombreCuenta = c.NombreCuenta;
                    ex.SaldoInicial = c.SaldoInicial;
                    ex.Debitos = c.Debitos;
                    ex.Creditos = c.Creditos;
                    ex.SaldoFinal = c.SaldoFinal;
                    ex.ArchivoOrigen = c.ArchivoOrigen;
                    ex.Observaciones = c.Observaciones;
                    ex.FechaCarga = c.FechaCarga;
                }
                else
                {
                    c.Id = cacheMayores.Count + 1;
                    cacheMayores.Add(c);
                }
            }

            return res;
        }

        private class ConciliacionFilaSql : ArrastreConciliacionRubroDto
        {
            public int Anio { get; set; }
            public int Mes { get; set; }
            public bool ValidadoPorAsesor { get; set; }
            public DateTime? FechaValidacion { get; set; }
            public int? UsuarioValidaId { get; set; }
            public string HashFuentes { get; set; }
        }

        public List<ArrastreConciliacionPeriodoDto> ObtenerConciliaciones(int ordenId)
        {
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            {
                if (!EsquemaFuentesDisponible(db)) return new List<ArrastreConciliacionPeriodoDto>();
                var filas = db.Database.SqlQuery<ConciliacionFilaSql>(@"
SELECT Anio,Mes,Rubro,Rubro AS TipoMayor,ValorDeclarado,ValorLevantadoSri,ValorMayor,
 DiferenciaDeclaradoVsMayor,DiferenciaDeclaradoVsLevantado,DiferenciaLevantadoVsMayor,
 EstadoConciliacion,ObservacionesJustificacion,EsJustificado,ValidadoPorAsesor,FechaValidacion,UsuarioValidaId,HashFuentes
FROM dbo.GTArrastreIvaConciliacion WHERE OrdenId=@orden ORDER BY Anio,Mes,Rubro",
                    new SqlParameter("@orden", ordenId)).ToList();
                return filas.GroupBy(f => new { f.Anio, f.Mes }).Select(g => new ArrastreConciliacionPeriodoDto {
                    PeriodoAnio = g.Key.Anio, PeriodoMes = g.Key.Mes,
                    NombrePeriodo = new System.Globalization.CultureInfo("es-EC").DateTimeFormat.GetMonthName(g.Key.Mes) + " " + g.Key.Anio,
                    ObservacionesAsesor = g.First().ObservacionesJustificacion,
                    ValidadoPorAsesor = g.All(f => f.ValidadoPorAsesor),
                    FechaValidacion = g.First().FechaValidacion, UsuarioValidaId = g.First().UsuarioValidaId,
                    HashFuentes = g.First().HashFuentes, Rubros = g.Cast<ArrastreConciliacionRubroDto>().ToList()
                }).ToList();
            }
        }

        public void GuardarConciliaciones(int ordenId, List<ArrastreConciliacionPeriodoDto> conciliaciones, int usuarioId)
        {
            if (conciliaciones == null) return;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                ExigirEsquemaFuentes(db);
                foreach (var p in conciliaciones)
                foreach (var r in p.Rubros)
                {
                    db.Database.ExecuteSqlCommand(@"
UPDATE dbo.GTArrastreIvaConciliacion WITH (UPDLOCK, SERIALIZABLE)
SET ValorDeclarado=@dec,ValorLevantadoSri=@sri,ValorMayor=@mayor,
 DiferenciaDeclaradoVsMayor=@dm,DiferenciaDeclaradoVsLevantado=@ds,DiferenciaLevantadoVsMayor=@sm,
 EstadoConciliacion=@estado,ObservacionesJustificacion=@obs,EsJustificado=@validado,
 ValidadoPorAsesor=@validado,FechaValidacion=@fecha,UsuarioValidaId=@usr,HashFuentes=@hash,FechaModificacion=GETDATE()
WHERE OrdenId=@orden AND Anio=@anio AND Mes=@mes AND Rubro=@rubro;
IF @@ROWCOUNT=0
INSERT INTO dbo.GTArrastreIvaConciliacion
(OrdenId,Anio,Mes,Rubro,ValorDeclarado,ValorLevantadoSri,ValorMayor,DiferenciaDeclaradoVsMayor,
 DiferenciaDeclaradoVsLevantado,DiferenciaLevantadoVsMayor,EstadoConciliacion,ObservacionesJustificacion,
 EsJustificado,ValidadoPorAsesor,FechaValidacion,UsuarioValidaId,HashFuentes)
VALUES(@orden,@anio,@mes,@rubro,@dec,@sri,@mayor,@dm,@ds,@sm,@estado,@obs,@validado,@validado,@fecha,@usr,@hash);",
                        new SqlParameter("@orden", ordenId), new SqlParameter("@anio", p.PeriodoAnio),
                        new SqlParameter("@mes", p.PeriodoMes), new SqlParameter("@rubro", r.TipoMayor),
                        new SqlParameter("@dec", r.ValorDeclarado), new SqlParameter("@sri", r.ValorLevantadoSri),
                        new SqlParameter("@mayor", r.ValorMayor), new SqlParameter("@dm", r.DiferenciaDeclaradoVsMayor),
                        new SqlParameter("@ds", r.DiferenciaDeclaradoVsLevantado), new SqlParameter("@sm", r.DiferenciaLevantadoVsMayor),
                        new SqlParameter("@estado", r.EstadoConciliacion), new SqlParameter("@obs", (object)p.ObservacionesAsesor ?? DBNull.Value),
                        new SqlParameter("@validado", p.ValidadoPorAsesor), new SqlParameter("@fecha", (object)p.FechaValidacion ?? DBNull.Value),
                        new SqlParameter("@usr", (object)p.UsuarioValidaId ?? DBNull.Value), new SqlParameter("@hash", (object)p.HashFuentes ?? DBNull.Value));
                }
                tx.Commit();
            }
        }

        public void RegistrarValidacionAsesor(int ordenId, int anio, int mes, string observaciones, bool validado, int usuarioId,
            ArrastreConciliacionPeriodoDto periodoActual)
        {
            ExigirAsesor(usuarioId);
            if (periodoActual == null || periodoActual.PeriodoAnio != anio || periodoActual.PeriodoMes != mes)
                throw new InvalidOperationException("El período seleccionado ya no está disponible. Recalcule el análisis.");
            if (string.IsNullOrWhiteSpace(observaciones) || observaciones.Length > 1000)
                throw new InvalidOperationException("La justificación es obligatoria y admite hasta 1000 caracteres.");
            periodoActual.ObservacionesAsesor = observaciones.Trim();
            periodoActual.ValidadoPorAsesor = validado;
            periodoActual.FechaValidacion = DateTime.Now;
            periodoActual.UsuarioValidaId = usuarioId;
            GuardarConciliaciones(ordenId, new List<ArrastreConciliacionPeriodoDto> { periodoActual }, usuarioId);
        }

        private static readonly ConcurrentDictionary<int, ArrastreCierreExpedienteDto> CacheCierrePorOrden =
            new ConcurrentDictionary<int, ArrastreCierreExpedienteDto>();

        public ArrastreCierreExpedienteDto ObtenerCierreExpediente(int ordenId, int ventaId)
        {
            int key = ordenId > 0 ? ordenId : ventaId;
            ArrastreCierreExpedienteDto cierre;
            if (CacheCierrePorOrden.TryGetValue(key, out cierre))
                return cierre;

            if (TablasDisponiblesEnBd() && ordenId > 0)
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var movCierre = db.Database.SqlQuery<ArrastreMovimientoDto>(@"
                            SELECT TOP (1) Id, ComprobanteId, OrdenId, FechaMovimiento, UsuarioId,
                                           TipoMovimiento, MontoMovimiento, SaldoDisponibleResultante,
                                           EstadoAnterior, EstadoNuevo, TipoDocumentoSustento,
                                           NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                            FROM dbo.GTArrastreIvaMovimientoComprobante WITH (NOLOCK)
                            WHERE OrdenId = @ordenId AND TipoMovimiento IN ('CIERRE_EXPEDIENTE', 'REAPERTURA_EXPEDIENTE')
                            ORDER BY Id DESC",
                            new SqlParameter("@ordenId", ordenId)).FirstOrDefault();

                        if (movCierre != null && string.Equals(movCierre.TipoMovimiento, "CIERRE_EXPEDIENTE", StringComparison.OrdinalIgnoreCase))
                        {
                            cierre = new ArrastreCierreExpedienteDto
                            {
                                OrdenId = ordenId,
                                VentaId = ventaId,
                                EsCerrado = true,
                                FechaCierre = movCierre.FechaMovimiento,
                                UsuarioCierreId = movCierre.UsuarioId,
                                ObservacionesCierre = movCierre.Observaciones,
                                HashControlConsolidado = movCierre.NumeroDocumentoSustento,
                                EstadoValidacion = "CERRADO"
                            };
                            return cierre;
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo consulta cierre en GTArrastreIvaMovimientoComprobante: {0}", ex.Message);
                }
            }

            return new ArrastreCierreExpedienteDto { OrdenId = ordenId, VentaId = ventaId, EsCerrado = false };
        }

        public bool CerrarExpediente(int ordenId, int ventaId, int usuarioId, string observaciones, string hashControl, string estadoValidacion, List<string> advertencias, List<string> bloqueos)
        {
            ExigirAsesor(usuarioId);
            if (bloqueos != null && bloqueos.Count > 0) throw new InvalidOperationException("El expediente tiene bloqueos pendientes.");
            ordenId = ResolverOrdenId(ordenId, ventaId);
            if (ordenId <= 0) throw new InvalidOperationException("La orden no existe.");
            int key = ordenId;
            var cierre = new ArrastreCierreExpedienteDto
            {
                OrdenId = ordenId,
                VentaId = ventaId,
                EsCerrado = true,
                FechaCierre = DateTime.Now,
                UsuarioCierreId = usuarioId,
                ObservacionesCierre = observaciones,
                HashControlConsolidado = hashControl,
                EstadoValidacion = estadoValidacion ?? "LISTO_PARA_GENERAR",
                Advertencias = advertencias != null ? new List<string>(advertencias) : new List<string>(),
                Bloqueos = bloqueos != null ? new List<string>(bloqueos) : new List<string>()
            };

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        if (ordenId > 0)
                        {
                            db.Database.ExecuteSqlCommand(@"
                                UPDATE dbo.GTORDENESDEVOLUCIONES
                                SET FechaActualizacion = GETDATE(),
                                    ActualizadoPor = @usr
                                WHERE Id = @ordenId",
                                new SqlParameter("@usr", usuarioId),
                                new SqlParameter("@ordenId", ordenId));
                        }

                        var primerCompId = db.Database.SqlQuery<int?>(
                            "SELECT TOP (1) Id FROM dbo.GTArrastreIvaComprobante WHERE OrdenId = @ordenId",
                            new SqlParameter("@ordenId", ordenId)).FirstOrDefault();

                        if (primerCompId.HasValue && primerCompId.Value > 0)
                        {
                            db.Database.ExecuteSqlCommand(@"
                                INSERT INTO dbo.GTArrastreIvaMovimientoComprobante (
                                    ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento,
                                    MontoMovimiento, SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo,
                                    TipoDocumentoSustento, NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                                ) VALUES (
                                    @ComprobanteId, @OrdenId, GETDATE(), @UsuarioId, 'CIERRE_EXPEDIENTE',
                                    0, 0, 'ACTIVO', 'CERRADO',
                                    'CIERRE_ANALISIS', @Hash, NULL, @Obs
                                )",
                                new SqlParameter("@ComprobanteId", primerCompId.Value),
                                new SqlParameter("@OrdenId", ordenId),
                                new SqlParameter("@UsuarioId", usuarioId),
                                new SqlParameter("@Hash", (object)hashControl ?? "N/A"),
                                new SqlParameter("@Obs", (object)observaciones ?? "Cierre formal del análisis de arrastre IVA."));
                        }
                        OrdenesDevolucionesGestionService.ActualizarEtapaArrastre(db, ordenId, usuarioId, true);
                        tx.Commit();
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("No se pudo guardar el cierre del expediente.", ex);
                }
            }

            else throw new InvalidOperationException("No está disponible la persistencia del expediente.");
            CacheCierrePorOrden[key] = cierre;
            return true;
        }

        public bool ReabrirExpediente(int ordenId, int ventaId, int usuarioId, string motivo)
        {
            ExigirAsesor(usuarioId);
            ordenId = ResolverOrdenId(ordenId, ventaId);
            if (ordenId <= 0) throw new InvalidOperationException("La orden no existe.");
            int key = ordenId;
            var cierre = ObtenerCierreExpediente(ordenId, ventaId);
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    using (var tx = db.Database.BeginTransaction())
                    {
                        if (ordenId > 0)
                        {
                            db.Database.ExecuteSqlCommand(@"
                                UPDATE dbo.GTORDENESDEVOLUCIONES
                                SET FechaActualizacion = GETDATE(),
                                    ActualizadoPor = @usr
                                WHERE Id = @ordenId",
                                new SqlParameter("@usr", usuarioId),
                                new SqlParameter("@ordenId", ordenId));
                        }

                        var primerCompId = db.Database.SqlQuery<int?>(
                            "SELECT TOP (1) Id FROM dbo.GTArrastreIvaComprobante WHERE OrdenId = @ordenId",
                            new SqlParameter("@ordenId", ordenId)).FirstOrDefault();

                        if (primerCompId.HasValue && primerCompId.Value > 0)
                        {
                            db.Database.ExecuteSqlCommand(@"
                                INSERT INTO dbo.GTArrastreIvaMovimientoComprobante (
                                    ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento,
                                    MontoMovimiento, SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo,
                                    TipoDocumentoSustento, NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                                ) VALUES (
                                    @ComprobanteId, @OrdenId, GETDATE(), @UsuarioId, 'REAPERTURA_EXPEDIENTE',
                                    0, 0, 'CERRADO', 'EN_PROCESO',
                                    'REAPERTURA_ANALISIS', '', NULL, @Obs
                                )",
                                new SqlParameter("@ComprobanteId", primerCompId.Value),
                                new SqlParameter("@OrdenId", ordenId),
                                new SqlParameter("@UsuarioId", usuarioId),
                                new SqlParameter("@Obs", (object)motivo ?? "Reapertura del expediente de arrastre IVA."));
                        }
                        OrdenesDevolucionesGestionService.ActualizarEtapaArrastre(db, ordenId, usuarioId, false);
                        tx.Commit();
                    }
                }
                catch (Exception ex)
                {
                    throw new InvalidOperationException("No se pudo guardar la reapertura del expediente.", ex);
                }
            }

            else throw new InvalidOperationException("No está disponible la persistencia del expediente.");
            cierre.EsCerrado = false;
            cierre.FechaCierre = null;
            cierre.ObservacionesCierre = "Reabierto: " + (motivo ?? "Reapertura solicitada por asesor");

            CacheCierrePorOrden[key] = cierre;
            return true;
        }

        public List<ArrastreDocumentoExpedienteDto> ObtenerDocumentosExpediente(int ordenId, int ventaId)
        {
            var docs = new List<ArrastreDocumentoExpedienteDto>();
            int targetId = ordenId > 0 ? ordenId : ventaId;

            var comps = ObtenerComprobantes(targetId);
            int xmlCount = comps.Count(c => c.EsElectronico);
            int sriCount = comps.Count(c => string.Equals(c.OrigenDato, "SRI_LISTADO", StringComparison.OrdinalIgnoreCase));

            if (xmlCount > 0)
            {
                docs.Add(new ArrastreDocumentoExpedienteDto
                {
                    Id = 1,
                    TipoDocumento = "XML_RETENCIONES",
                    Descripcion = "Comprobantes electrónicos de retención en formato XML",
                    NombreArchivo = string.Format("Retenciones_XML_Orden_{0}.zip", targetId),
                    Formato = "XML",
                    CantidadRegistros = xmlCount,
                    MontoTotalAsociado = comps.Where(c => c.EsElectronico).Sum(c => c.ValorRetenidoTotal),
                    Estado = "DISPONIBLE"
                });
            }

            if (sriCount > 0)
            {
                docs.Add(new ArrastreDocumentoExpedienteDto
                {
                    Id = 2,
                    TipoDocumento = "LISTADO_SRI",
                    Descripcion = "Listado institucional de retenciones descargado del SRI",
                    NombreArchivo = string.Format("Listado_SRI_Orden_{0}.xlsx", targetId),
                    Formato = "XLSX",
                    CantidadRegistros = sriCount,
                    MontoTotalAsociado = comps.Where(c => string.Equals(c.OrigenDato, "SRI_LISTADO", StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorRetenidoTotal),
                    Estado = "DISPONIBLE"
                });
            }

            var periodos = ObtenerPeriodos(targetId);
            if (periodos != null && periodos.Count > 0)
            {
                docs.Add(new ArrastreDocumentoExpedienteDto
                {
                    Id = 3,
                    TipoDocumento = "FORMULARIO_104",
                    Descripcion = "Declaraciones mensuales Formulario 104 del período analizado",
                    NombreArchivo = string.Format("Declaraciones_104_Orden_{0}.csv", targetId),
                    Formato = "CSV",
                    CantidadRegistros = periodos.Count,
                    MontoTotalAsociado = periodos.Sum(p => p.Dec609),
                    Estado = "DISPONIBLE"
                });
            }

            var mayores = ObtenerMayores(targetId);
            if (mayores != null && mayores.Count > 0)
            {
                docs.Add(new ArrastreDocumentoExpedienteDto
                {
                    Id = 4,
                    TipoDocumento = "MAYOR_CONTABLE",
                    Descripcion = "Libros mayores contables de las 5 cuentas del IVA",
                    NombreArchivo = string.Format("Mayores_Contables_Orden_{0}.xlsx", targetId),
                    Formato = "XLSX",
                    CantidadRegistros = mayores.Count,
                    MontoTotalAsociado = mayores.Sum(m => m.SaldoFinal),
                    Estado = "DISPONIBLE"
                });
            }

            docs.Add(new ArrastreDocumentoExpedienteDto
            {
                Id = 5,
                TipoDocumento = "LISTADO_OFICIAL_RETENCIONES",
                Descripcion = "Listado oficial de retenciones generado para soporte de solicitud",
                NombreArchivo = string.Format("Listado_Oficial_Retenciones_Orden_{0}.xlsx", targetId),
                Formato = "XLSX",
                CantidadRegistros = comps.Count(c => c.EsAprobado && !c.AlertaCaducidad5Anios),
                MontoTotalAsociado = comps.Where(c => c.EsAprobado && !c.AlertaCaducidad5Anios).Sum(c => c.ValorRetenidoTotal),
                Estado = comps.Any(c => c.EsAprobado && !c.AlertaCaducidad5Anios) ? "LISTO_PARA_GENERAR" : "PENDIENTE"
            });

            docs.Add(new ArrastreDocumentoExpedienteDto
            {
                Id = 6,
                TipoDocumento = "REPORTE_CONSOLIDADO",
                Descripcion = "Reporte integral de Análisis de Arrastre IVA (8 Hojas Metodológicas)",
                NombreArchivo = string.Format("Analisis_Arrastre_Consolidado_Orden_{0}.xlsx", targetId),
                Formato = "XLSX",
                CantidadRegistros = periodos != null ? periodos.Count : 0,
                MontoTotalAsociado = periodos != null ? periodos.Sum(p => p.Dec609) : 0,
                Estado = "LISTO_PARA_GENERAR"
            });

            docs.Add(new ArrastreDocumentoExpedienteDto
            {
                Id = 7,
                TipoDocumento = "BORRADOR_SOLICITUD",
                Descripcion = "Carátula y borrador técnico de solicitud de devolución de retenciones",
                NombreArchivo = string.Format("Borrador_Solicitud_Devolucion_Orden_{0}.xlsx", targetId),
                Formato = "XLSX",
                CantidadRegistros = comps.Count(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase)),
                MontoTotalAsociado = comps.Where(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase)).Sum(c => c.ValorDisponible),
                Estado = comps.Any(c => string.Equals(c.EstadoElegibilidad, "ELEGIBLE", StringComparison.OrdinalIgnoreCase)) ? "LISTO_PARA_GENERAR" : "PENDIENTE"
            });

            return docs;
        }

        #region Persistencia Física de Entregables (OrdenesDevoluciones/{ordenId}/ENTREGABLES_ARRASTRE/)

        public static string ObtenerCarpetaEntregables(int ordenId)
        {
            string carpetaRelativa = string.Format("~/Documentos/OrdenesDevoluciones/{0}/ENTREGABLES_ARRASTRE/", ordenId);
            string fisica = HostingEnvironment.IsHosted ? HostingEnvironment.MapPath(carpetaRelativa) : null;
            if (string.IsNullOrEmpty(fisica) || fisica.IndexOf("System32", StringComparison.OrdinalIgnoreCase) >= 0 || fisica.IndexOf("WindowsPowerShell", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string devRoot = @"c:\Users\ameli\source\repos\CRM\AspxMvc";
                string baseDir = Directory.Exists(devRoot) ? devRoot : AppDomain.CurrentDomain.BaseDirectory;
                fisica = Path.Combine(baseDir, "Documentos", "OrdenesDevoluciones", ordenId.ToString(), "ENTREGABLES_ARRASTRE");
            }
            if (!Directory.Exists(fisica))
            {
                Directory.CreateDirectory(fisica);
            }
            return fisica;
        }

        public static void GuardarEntregableFisico(int ordenId, string nombreArchivo, byte[] contenido)
        {
            if (ordenId <= 0 || string.IsNullOrEmpty(nombreArchivo) || contenido == null || contenido.Length == 0) return;

            string cadena = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
            string nombreLimpio = Path.GetFileName(nombreArchivo);
            int clienteId = 0, ventaId = 0;
            try
            {
                using (var cnMeta = new SqlConnection(cadena))
                using (var cmdMeta = new SqlCommand(@"SELECT TOP 1 ISNULL(V.idCliente, 0) AS ClienteId, ISNULL(O.VentaId, 0) AS VentaId
FROM dbo.GTORDENESDEVOLUCIONES O WITH (NOLOCK)
LEFT JOIN dbo.GTCLIENTESSERVICIOS V WITH (NOLOCK) ON V.sec = O.VentaId
WHERE O.Id = @id OR O.VentaId = @id", cnMeta))
                {
                    cmdMeta.Parameters.AddWithValue("@id", ordenId);
                    cnMeta.Open();
                    using (var rd = cmdMeta.ExecuteReader())
                    {
                        if (rd.Read())
                        {
                            clienteId = Convert.ToInt32(rd["ClienteId"]);
                            ventaId = Convert.ToInt32(rd["VentaId"]);
                        }
                    }
                }
            }
            catch { }

            string nombreCloud = "Arrastre_O" + ordenId + "_" + nombreLimpio;
            string rutaCloud = clienteId > 0
                ? AspxMvc.Clases.OneDriveStorageService.SubirBytesCliente(clienteId, "DEVOLUCIONES", nombreCloud, contenido)
                : AspxMvc.Clases.OneDriveStorageService.SubirBytesSinCliente("DEVOLUCIONES", "ARRASTRE_IVA", nombreCloud, contenido);

            if (clienteId <= 0) return;

            int usuarioId = 0;
            try
            {
                var ctx = System.Web.HttpContext.Current;
                if (ctx != null && ctx.Session != null && ctx.Session["userId"] != null)
                    int.TryParse(Convert.ToString(ctx.Session["userId"]), out usuarioId);
            }
            catch { }

            string comentario = string.Format(
                "Entregable de análisis de arrastre IVA. Venta #{0}. Orden #{1}. Archivo: {2}",
                ventaId, ordenId, nombreLimpio);
            if (comentario.Length > 2000) comentario = comentario.Substring(0, 2000);

            try
            {
                using (var cn = new SqlConnection(cadena))
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                    BEGIN
                        IF EXISTS (SELECT 1 FROM dbo.Xperticia360Atencion WITH (UPDLOCK, HOLDLOCK)
                                   WHERE ClienteId = @cli AND ArchivoRuta = @ruta)
                        BEGIN
                            UPDATE dbo.Xperticia360Atencion
                            SET FechaAtencion = GETDATE(),
                                ArchivoTamanoBytes = @tam,
                                UsuarioId = CASE WHEN @usr > 0 THEN @usr ELSE UsuarioId END
                            WHERE ClienteId = @cli AND ArchivoRuta = @ruta;
                        END
                        ELSE
                        BEGIN
                            INSERT INTO dbo.Xperticia360Atencion
                                (ClienteId, UsuarioId, FechaAtencion, TipoAtencion, Estado, Comentario, ArchivoNombre, ArchivoRuta, ArchivoTipo, ArchivoTamanoBytes)
                            VALUES
                                (@cli, @usr, GETDATE(), N'Entregable análisis de IVA', N'RESUELTO', @com, @nom, @ruta, @mime, @tam);
                        END
                    END", cn))
                {
                    cmd.Parameters.AddWithValue("@cli", clienteId);
                    cmd.Parameters.AddWithValue("@usr", Math.Max(0, usuarioId));
                    cmd.Parameters.AddWithValue("@com", comentario);
                    cmd.Parameters.AddWithValue("@nom", nombreLimpio);
                    cmd.Parameters.AddWithValue("@ruta", rutaCloud);
                    cmd.Parameters.AddWithValue("@mime", System.Web.MimeMapping.GetMimeMapping(nombreLimpio) ?? "application/octet-stream");
                    cmd.Parameters.AddWithValue("@tam", contenido.Length);
                    cn.Open();
                    cmd.ExecuteNonQuery();
                }
            }
            catch
            {
                // Rollback compensatorio solo si la fila aún no quedó registrada en SQL
                bool existeEnSql = false;
                try
                {
                    using (var cnChk = new SqlConnection(cadena))
                    using (var cmdChk = new SqlCommand("SELECT COUNT(1) FROM dbo.Xperticia360Atencion WHERE ClienteId = @cli AND ArchivoRuta = @ruta", cnChk))
                    {
                        cmdChk.Parameters.AddWithValue("@cli", clienteId);
                        cmdChk.Parameters.AddWithValue("@ruta", rutaCloud);
                        cnChk.Open();
                        existeEnSql = Convert.ToInt32(cmdChk.ExecuteScalar()) > 0;
                    }
                }
                catch { }
                if (!existeEnSql)
                    AspxMvc.Clases.OneDriveStorageService.EliminarSiExiste(rutaCloud);
                throw;
            }
        }

        public static byte[] ObtenerEntregableFisico(int ordenId, string nombreArchivo)
        {
            if (ordenId <= 0 || string.IsNullOrEmpty(nombreArchivo)) return null;

            string nombreLimpio = Path.GetFileName(nombreArchivo);
            try
            {
                string cadena = System.Configuration.ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"].ConnectionString;
                string rutaCloud = null;
                using (var cn = new SqlConnection(cadena))
                using (var cmd = new SqlCommand(@"
                    IF OBJECT_ID('dbo.Xperticia360Atencion', 'U') IS NOT NULL
                    BEGIN
                        SELECT TOP 1 ArchivoRuta
                        FROM dbo.Xperticia360Atencion WITH (NOLOCK)
                        WHERE ArchivoNombre = @nom
                          AND ArchivoRuta LIKE 'onedrive:%'
                          AND Comentario LIKE @ordPat
                        ORDER BY Id DESC;
                    END", cn))
                {
                    cmd.Parameters.AddWithValue("@nom", nombreLimpio);
                    cmd.Parameters.AddWithValue("@ordPat", "%Orden #" + ordenId + ".%");
                    cn.Open();
                    object val = cmd.ExecuteScalar();
                    if (val != null && val != DBNull.Value) rutaCloud = Convert.ToString(val);
                }

                if (AspxMvc.Clases.OneDriveStorageService.EsReferencia(rutaCloud))
                    return AspxMvc.Clases.OneDriveStorageService.DescargarBytes(rutaCloud);
            }
            catch { }

            string carpeta = ObtenerCarpetaEntregables(ordenId);
            string ruta = Path.Combine(carpeta, nombreArchivo);
            if (File.Exists(ruta))
            {
                return File.ReadAllBytes(ruta);
            }
            return null;
        }

        public static List<ArrastreArchivoInventarioDto> ObtenerInventarioArchivosCd(int ordenId, int ventaId, bool aplicarSociedad)
        {
            int targetId = ordenId > 0 ? ordenId : ventaId;
            var lista = new List<ArrastreArchivoInventarioDto>();
            string carpeta = ObtenerCarpetaEntregables(targetId);

            var definiciones = new[]
            {
                new { Id = 1, Tipo = "LISTADO_OFICIAL_SRI", Descripcion = "Listado Oficial de Retenciones SRI", Nombre = "Listado Oficial de Retenciones SRI.xlsx", Formato = "XLSX" },
                new { Id = 2, Tipo = "MAYORES_CONTABLES", Descripcion = "Libros Mayores Contables de Cuentas de IVA", Nombre = string.Format("Mayores_Contables_IVA_Orden_{0}.xlsx", targetId), Formato = "XLSX" },
                new { Id = 3, Tipo = "DECLARACIONES_104", Descripcion = "Declaraciones Mensuales Formulario 104 del Período", Nombre = string.Format("Declaraciones_104_Orden_{0}.csv", targetId), Formato = "CSV" },
                new { Id = 4, Tipo = "SOLICITUD_DEVOLUCION", Descripcion = "Solicitud Oficial de Devolución de Retenciones (Art. 69)", Nombre = string.Format("Solicitud_Devolucion_SRI_Orden_{0}.docx", targetId), Formato = "DOCX" }
            };

            foreach (var d in definiciones)
            {
                string ruta = Path.Combine(carpeta, d.Nombre);
                bool existe = File.Exists(ruta);
                long tamano = 0;
                string md5 = string.Empty;
                DateTime? mod = null;

                if (existe)
                {
                    try
                    {
                        var fi = new FileInfo(ruta);
                        tamano = fi.Length;
                        mod = fi.LastWriteTime;
                        byte[] bytes = File.ReadAllBytes(ruta);
                        md5 = ArrastreIvaExportService.CalcularMd5(bytes);
                    }
                    catch { }
                }

                lista.Add(new ArrastreArchivoInventarioDto
                {
                    Id = d.Id,
                    TipoDocumento = d.Tipo,
                    Descripcion = d.Descripcion,
                    NombreArchivo = d.Nombre,
                    Formato = d.Formato,
                    RutaFisica = ruta,
                    TamanoBytes = tamano,
                    HashMd5 = md5,
                    ExisteEnDisco = existe,
                    IncluirEnCd = true,
                    FechaModificacion = mod
                });
            }

            return lista;
        }

        public ResultadoAprobacionMasivaDto AprobarTodoElegibles(
            int ordenId,
            int usuarioId,
            out int yaAprobados,
            out int omitidosNoElegibles,
            out List<string> motivosOmitidos)
        {
            yaAprobados = 0;
            omitidosNoElegibles = 0;
            motivosOmitidos = new List<string>();
            if (ordenId <= 0)
                throw new ArgumentException("El OrdenId debe ser mayor a cero.");

            ExigirAsesor(usuarioId);
            var todos = ObtenerComprobantes(ordenId) ?? new List<ArrastreComprobanteDto>();
            ArrastreIvaConciliacionService.ConciliarComprobantesIndividuales(todos);
            foreach (var c in todos)
                ArrastreIvaCalculatorService.EvaluarElegibilidadYCaducidad(c, DateTime.Today);

            var elegiblesIds = new List<int>();
            foreach (var c in todos)
            {
                if (c.EsAprobado)
                {
                    yaAprobados++;
                    continue;
                }
                if (string.Equals(c.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                {
                    omitidosNoElegibles++;
                    continue;
                }

                string motivo;
                if (ArrastreIvaConciliacionService.ValidarAprobacionMasiva(c, c.PeriodoFiscalAnio, c.PeriodoFiscalMes, out motivo))
                {
                    elegiblesIds.Add(c.Id);
                }
                else
                {
                    omitidosNoElegibles++;
                    if (motivosOmitidos.Count < 8)
                        motivosOmitidos.Add(string.Format("{0} ({1:D2}/{2}): {3}", c.NumeroComprobanteRetencionFormateado, c.PeriodoFiscalMes, c.PeriodoFiscalAnio, motivo));
                }
            }

            if (elegiblesIds.Count == 0)
                return new ResultadoAprobacionMasivaDto();

            var res = AprobarComprobantesMasivo(ordenId, elegiblesIds, usuarioId, "Aprobación masiva (Aprobar Todo).");
            if (res.Mensajes != null && res.Mensajes.Count > 0)
                motivosOmitidos.AddRange(res.Mensajes.Take(5));
            return res;
        }

        public int GuardarAvanceIncompletoRetenciones(
            int ordenId,
            int usuarioId,
            IEnumerable<int> idsSeleccionados,
            IDictionary<int, string> notasPendientes,
            string mesesAbiertos)
        {
            if (ordenId <= 0) throw new ArgumentException("OrdenId inválido.");
            if (!TablasDisponiblesEnBd()) return 0;

            int usrId = usuarioId > 0 ? usuarioId : 54;
            var comps = ObtenerComprobantes(ordenId) ?? new List<ArrastreComprobanteDto>();
            var porId = comps.ToDictionary(c => c.Id);

            var idsValidos = (idsSeleccionados ?? Enumerable.Empty<int>())
                .Where(id => porId.ContainsKey(id)
                    && !porId[id].EsAprobado
                    && !string.Equals(porId[id].EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                .Distinct()
                .ToList();

            int notasActualizadas = 0;
            using (var db = new Datos.DB_9AE444_facturacionAvEntities())
            using (var tx = db.Database.BeginTransaction())
            {
                if (notasPendientes != null)
                {
                    foreach (var kv in notasPendientes)
                    {
                        if (string.IsNullOrWhiteSpace(kv.Value)) continue;
                        ArrastreComprobanteDto comp;
                        if (!porId.TryGetValue(kv.Key, out comp) || comp == null) continue;
                        if (comp.EsAprobado || string.Equals(comp.EstadoAprobacion, EstadoAprobacionComprobante.Rechazado, StringComparison.OrdinalIgnoreCase))
                            continue;

                        string nota = kv.Value.Trim();
                        if (nota.Length > 450) nota = nota.Substring(0, 450);
                        if (string.Equals((comp.ObservacionesAuditoria ?? "").Trim(), nota, StringComparison.Ordinal))
                            continue;

                        db.Database.ExecuteSqlCommand(
                            "UPDATE dbo.GTArrastreIvaComprobante SET ObservacionesAuditoria = @obs WHERE Id = @id AND OrdenId = @ordenId AND UPPER(ISNULL(EstadoAuditoria,'')) = 'PENDIENTE';",
                            new SqlParameter("@obs", nota),
                            new SqlParameter("@id", kv.Key),
                            new SqlParameter("@ordenId", ordenId));
                        notasActualizadas++;
                    }
                }

                if (comps.Count > 0)
                {
                    int compAnchorId = comps[0].Id;
                    string estadoAnchor = string.IsNullOrWhiteSpace(comps[0].EstadoAuditoria) ? "PENDIENTE" : comps[0].EstadoAuditoria.Trim();
                    string loteKey = "BORRADOR_" + DateTime.UtcNow.Ticks.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    string idsCsv = string.Join(",", idsValidos);
                    string mesesClean = (mesesAbiertos ?? "").Trim();
                    if (mesesClean.Length > 180) mesesClean = mesesClean.Substring(0, 180);

                    var fragmentos = new List<string>();
                    string carga = "SEL:" + idsCsv + "|MES:" + mesesClean;
                    for (int idx = 0; idx < carga.Length; idx += 450)
                        fragmentos.Add(carga.Substring(idx, Math.Min(450, carga.Length - idx)));
                    if (fragmentos.Count == 0) fragmentos.Add("SEL:|MES:" + mesesClean);

                    foreach (string frag in fragmentos)
                    {
                        db.Database.ExecuteSqlCommand(@"
                            INSERT INTO dbo.GTArrastreIvaMovimientoComprobante (
                                ComprobanteId, OrdenId, FechaMovimiento, UsuarioId, TipoMovimiento,
                                MontoMovimiento, SaldoDisponibleResultante, EstadoAnterior, EstadoNuevo,
                                TipoDocumentoSustento, NumeroDocumentoSustento, ExpedienteDocumentoId, Observaciones
                            ) VALUES (
                                @compId, @ordenId, GETDATE(), @usr, 'AVANCE_BORRADOR',
                                0, 0, @estAnt, @estNvo,
                                'BORRADOR_HOJA4', @lote, NULL, @obs
                            );",
                            new SqlParameter("@compId", compAnchorId),
                            new SqlParameter("@ordenId", ordenId),
                            new SqlParameter("@usr", usrId),
                            new SqlParameter("@estAnt", estadoAnchor),
                            new SqlParameter("@estNvo", estadoAnchor),
                            new SqlParameter("@lote", loteKey),
                            new SqlParameter("@obs", frag));
                    }
                }

                tx.Commit();
            }

            return idsValidos.Count + notasActualizadas;
        }

        public void ObtenerAvanceIncompletoRetenciones(
            int ordenId,
            out HashSet<int> idsSeleccionados,
            out HashSet<string> mesesAbiertos)
        {
            idsSeleccionados = new HashSet<int>();
            mesesAbiertos = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ordenId <= 0 || !TablasDisponiblesEnBd()) return;

            try
            {
                using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                {
                    string ultimoLote = db.Database.SqlQuery<string>(@"
                        SELECT TOP (1) NumeroDocumentoSustento
                        FROM dbo.GTArrastreIvaMovimientoComprobante WITH (NOLOCK)
                        WHERE OrdenId = @ordenId AND TipoMovimiento = 'AVANCE_BORRADOR'
                        ORDER BY FechaMovimiento DESC, Id DESC;",
                        new SqlParameter("@ordenId", ordenId)).FirstOrDefault();

                    if (string.IsNullOrWhiteSpace(ultimoLote)) return;

                    var fragmentos = db.Database.SqlQuery<string>(@"
                        SELECT Observaciones
                        FROM dbo.GTArrastreIvaMovimientoComprobante WITH (NOLOCK)
                        WHERE OrdenId = @ordenId AND TipoMovimiento = 'AVANCE_BORRADOR' AND NumeroDocumentoSustento = @lote
                        ORDER BY Id ASC;",
                        new SqlParameter("@ordenId", ordenId),
                        new SqlParameter("@lote", ultimoLote)).ToList();

                    string completo = string.Concat(fragmentos.Select(f => f ?? ""));
                    if (string.IsNullOrWhiteSpace(completo)) return;

                    string selPart = "";
                    string mesPart = "";
                    foreach (var seg in completo.Split('|'))
                    {
                        if (seg.StartsWith("SEL:", StringComparison.OrdinalIgnoreCase)) selPart = seg.Substring(4);
                        else if (seg.StartsWith("MES:", StringComparison.OrdinalIgnoreCase)) mesPart = seg.Substring(4);
                    }

                    foreach (var s in selPart.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        int idVal;
                        if (int.TryParse(s.Trim(), out idVal) && idVal > 0) idsSeleccionados.Add(idVal);
                    }
                    foreach (var m in mesPart.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (!string.IsNullOrWhiteSpace(m)) mesesAbiertos.Add(m.Trim());
                    }
                }
            }
            catch
            {
            }
        }

        #endregion
    }
}
