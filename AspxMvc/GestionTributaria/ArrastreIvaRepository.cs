using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public class ArrastreIvaRepository
    {
        // Almacén seguro en memoria para simulación y fallback cuando las tablas SQL aún no han sido desplegadas
        private static readonly ConcurrentDictionary<int, List<ArrastrePeriodoDto>> CachePeriodosPorOrden =
            new ConcurrentDictionary<int, List<ArrastrePeriodoDto>>();

        private static readonly ConcurrentDictionary<int, List<ArrastreComprobanteDto>> CacheComprobantesPorOrden =
            new ConcurrentDictionary<int, List<ArrastreComprobanteDto>>();

        private static readonly ConcurrentDictionary<int, List<ArrastreMovimientoDto>> CacheMovimientosPorOrden =
            new ConcurrentDictionary<int, List<ArrastreMovimientoDto>>();

        private static readonly ConcurrentDictionary<int, List<ArrastreCuentaMayorDto>> CacheMayoresPorOrden =
            new ConcurrentDictionary<int, List<ArrastreCuentaMayorDto>>();

        private static readonly ConcurrentDictionary<int, List<ArrastreConciliacionPeriodoDto>> CacheConciliacionesPorOrden =
            new ConcurrentDictionary<int, List<ArrastreConciliacionPeriodoDto>>();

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

        public void GuardarPeriodos(int ordenId, List<ArrastrePeriodoDto> periodos, int usuarioId)
        {
            if (periodos == null) return;

            CachePeriodosPorOrden[ordenId] = new List<ArrastrePeriodoDto>(periodos);

            if (usuarioId <= 0)
                usuarioId = 54; // Fallback admin para Foreign Key de Usuario

            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        foreach (var p in periodos)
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
                                new SqlParameter("@obs", (object)p.ObservacionesAuditoria ?? DBNull.Value),
                                new SqlParameter("@usr", usuarioId));
                        }
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceError("Fallo escritura BD GTArrastreIvaPeriodo: {0}", ex);
                    throw new InvalidOperationException("No se pudo guardar la información del Formulario 104 en la base de datos: " + ex.Message, ex);
                }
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

        public List<ArrastreComprobanteDto> ObtenerComprobantes(int ordenId)
        {
            if (TablasDisponiblesEnBd())
            {
                try
                {
                    using (var db = new Datos.DB_9AE444_facturacionAvEntities())
                    {
                        var lista = db.Database.SqlQuery<ArrastreComprobanteDto>(@"
                            SELECT * FROM dbo.GTArrastreIvaComprobante WITH (NOLOCK)
                            WHERE OrdenId = @ordenId AND EstadoAuditoria != 'ANULADO'
                            ORDER BY FechaEmisionRetencion",
                            new SqlParameter("@ordenId", ordenId)).ToList();
                        if (lista.Count > 0)
                            return lista;
                    }
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Trace.TraceWarning("Fallo lectura BD GTArrastreIvaComprobante: {0}", ex.Message);
                }
            }

            List<ArrastreComprobanteDto> cached;
            if (CacheComprobantesPorOrden.TryGetValue(ordenId, out cached))
                return cached;

            return new List<ArrastreComprobanteDto>();
        }

        public void AgregarComprobante(int ordenId, ArrastreComprobanteDto comp, int usuarioId)
        {
            if (comp == null) return;

            var lista = CacheComprobantesPorOrden.GetOrAdd(ordenId, k => new List<ArrastreComprobanteDto>());
            comp.Id = lista.Count + 1;
            lista.Add(comp);

            // Registrar movimiento inicial de ingreso
            var mov = new ArrastreMovimientoDto
            {
                Id = lista.Count,
                ComprobanteId = comp.Id,
                OrdenId = ordenId,
                FechaMovimiento = DateTime.Now,
                UsuarioId = usuarioId,
                TipoMovimiento = TipoMovimientoArrastre.IngresoOriginal,
                MontoMovimiento = comp.ValorRetenidoTotal,
                SaldoDisponibleResultante = comp.ValorDisponible,
                EstadoAnterior = "NUEVO",
                EstadoNuevo = comp.EstadoAuditoria,
                TipoDocumentoSustento = comp.EsElectronico ? "XML_ELECTRONICO" : "FISICO",
                NumeroDocumentoSustento = comp.NumeroComprobanteRetencionFormateado,
                Observaciones = "Carga inicial de retención"
            };

            var movs = CacheMovimientosPorOrden.GetOrAdd(ordenId, k => new List<ArrastreMovimientoDto>());
            movs.Add(mov);
        }

        public List<ArrastreMovimientoDto> ObtenerMovimientos(int ordenId)
        {
            List<ArrastreMovimientoDto> cached;
            if (CacheMovimientosPorOrden.TryGetValue(ordenId, out cached))
                return cached;

            return new List<ArrastreMovimientoDto>();
        }

        public ArrastreComprobanteDto BuscarComprobanteExistente(int ordenId, string claveAcceso, string ruc, string estab, string pto, string sec)
        {
            var comps = ObtenerComprobantes(ordenId);
            if (comps == null || comps.Count == 0) return null;

            if (!string.IsNullOrEmpty(claveAcceso) && claveAcceso.Length == 49)
            {
                var encontrado = comps.FirstOrDefault(c => string.Equals(c.ClaveAccesoSRI, claveAcceso, StringComparison.OrdinalIgnoreCase));
                if (encontrado != null) return encontrado;
            }

            if (!string.IsNullOrEmpty(ruc) && !string.IsNullOrEmpty(sec))
            {
                return comps.FirstOrDefault(c => string.Equals(c.RucEmisor, ruc, StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(c.SecuencialRetencion, sec, StringComparison.OrdinalIgnoreCase) &&
                    (string.IsNullOrEmpty(estab) || string.Equals(c.EstablecimientoRetencion, estab, StringComparison.OrdinalIgnoreCase)));
            }

            return null;
        }

        public void ActualizarComprobante(int ordenId, ArrastreComprobanteDto comp)
        {
            var lista = ObtenerComprobantes(ordenId);
            var existente = lista.FirstOrDefault(c => c.Id == comp.Id);
            if (existente != null)
            {
                existente.ExisteEnLevantamientoSri = comp.ExisteEnLevantamientoSri;
                existente.ExisteEnXml = comp.ExisteEnXml;
                existente.DiferenciaValorSriVsXml = comp.DiferenciaValorSriVsXml;
                existente.ObservacionConciliacion = comp.ObservacionConciliacion;
                existente.EstadoAuditoria = comp.EstadoAuditoria;
            }
        }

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
            if (mayores == null) return;
            foreach (var m in mayores)
            {
                AgregarMayor(ordenId, m, usuarioId);
            }
        }

        public List<ArrastreConciliacionPeriodoDto> ObtenerConciliaciones(int ordenId)
        {
            List<ArrastreConciliacionPeriodoDto> cached;
            if (CacheConciliacionesPorOrden.TryGetValue(ordenId, out cached))
                return cached;

            return new List<ArrastreConciliacionPeriodoDto>();
        }

        public void GuardarConciliaciones(int ordenId, List<ArrastreConciliacionPeriodoDto> conciliaciones, int usuarioId)
        {
            if (conciliaciones == null) return;
            CacheConciliacionesPorOrden[ordenId] = new List<ArrastreConciliacionPeriodoDto>(conciliaciones);
        }

        public void RegistrarValidacionAsesor(int ordenId, int anio, int mes, string observaciones, bool validado, int usuarioId)
        {
            var lista = CacheConciliacionesPorOrden.GetOrAdd(ordenId, k => new List<ArrastreConciliacionPeriodoDto>());
            var item = lista.FirstOrDefault(c => c.PeriodoAnio == anio && c.PeriodoMes == mes);
            if (item == null)
            {
                item = new ArrastreConciliacionPeriodoDto
                {
                    PeriodoAnio = anio,
                    PeriodoMes = mes
                };
                lista.Add(item);
            }

            item.ObservacionesAsesor = observaciones;
            item.ValidadoPorAsesor = validado;
            item.FechaValidacion = DateTime.Now;
            item.UsuarioValidaId = usuarioId;

            // Solo si todas las diferencias han sido justificadas o validadas puede quedar marcado como CONCILIADO
            if (validado && !string.IsNullOrWhiteSpace(observaciones))
            {
                item.EstadoGlobalPeriodo = EstadoConciliacionEnum.Conciliado;
                item.TieneDiferenciasSinResolver = false;
            }
        }
    }
}
