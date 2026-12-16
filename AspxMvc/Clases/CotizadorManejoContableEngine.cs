using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AspxMvc.Clases
{
    /// <summary>
    /// Motor único de cálculo para Manejo Contable (Integral y Supervisión).
    /// Conserva las fórmulas y secuencia matemática de COTIZADOR MANEJO CONTABLE.xlsx.
    /// </summary>
    public static class CotizadorManejoContableEngine
    {
        public static CotizacionMcResultadoDto Calcular(
            CotizacionMcSolicitudDto solicitud,
            IList<ParametroMcDto> parametros,
            IList<OperacionMcDto> catalogoOperaciones,
            IList<ServicioAdicionalMcDto> catalogoServicios)
        {
            if (solicitud == null) throw new ArgumentNullException(nameof(solicitud));

            var mapaParams = (parametros ?? new List<ParametroMcDto>())
                .Where(p => !string.IsNullOrWhiteSpace(p.Codigo))
                .GroupBy(p => p.Codigo.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => g.First().ValorDecimal);

            var res = new CotizacionMcResultadoDto
            {
                Modalidad = NormalizarModalidad(solicitud.Modalidad),
                TipoEmpresa = NormalizarTipoEmpresa(solicitud.TipoEmpresa),
                EsAgenteRetencion = solicitud.EsAgenteRetencion,
                NumeroSucursales = Math.Max(0, solicitud.NumeroSucursales)
            };

            // 1. Parámetros base de costo hora (hoja COSTO HORA)
            decimal sueldoBase = ObtenerParametro(mapaParams, "SUELDO_BASE_COLABORADOR", 600m, res.Alertas, true);
            decimal aportePatronalPct = ObtenerParametro(mapaParams, "APORTE_PATRONAL_PCT", 0.1215m, res.Alertas, false);
            decimal decimoTercero = ObtenerParametro(mapaParams, "DECIMO_TERCERO_MES", 50m, res.Alertas, false);
            decimal decimoCuarto = ObtenerParametro(mapaParams, "DECIMO_CUARTO_MES", 40.17m, res.Alertas, false);
            decimal vacaciones = ObtenerParametro(mapaParams, "VACACIONES_MES", 25m, res.Alertas, false);
            decimal fondosReservaPct = ObtenerParametro(mapaParams, "FONDOS_RESERVA_PCT", 0.0833m, res.Alertas, false);
            decimal horasBase = ObtenerParametro(mapaParams, "HORAS_MES_BASE", 240m, res.Alertas, true);
            decimal costosFijosVariablesMes = ObtenerParametro(mapaParams, "COSTOS_FIJOS_VARIABLES_MES", 2500m, res.Alertas, true);

            decimal margenObjetivo = solicitud.MargenPersonalizado.HasValue
                ? solicitud.MargenPersonalizado.Value
                : ObtenerParametro(mapaParams, "MARGEN_OBJETIVO_PCT", 0.30m, res.Alertas, true);

            decimal recargoBienesPct = ObtenerParametro(mapaParams, "RECARGO_BIENES_PCT", 0.20m, res.Alertas, false);
            decimal recargoRetencionPct = ObtenerParametro(mapaParams, "RECARGO_AGENTE_RETENCION_PCT", 0.10m, res.Alertas, false);

            if (horasBase <= 0m)
            {
                horasBase = 240m;
                res.Alertas.Add("El parámetro HORAS_MES_BASE debe ser mayor a cero; se aplicó 240 horas por seguridad.");
            }

            if (margenObjetivo < 0m || margenObjetivo >= 1m)
            {
                res.Alertas.Add("El margen objetivo debe ser mayor o igual a 0% y menor al 100%. Se ajustó a 30% para evitar división por cero.");
                margenObjetivo = 0.30m;
            }

            decimal costoMensualColaborador = sueldoBase
                + (sueldoBase * aportePatronalPct)
                + decimoTercero
                + decimoCuarto
                + vacaciones
                + (sueldoBase * fondosReservaPct);

            res.CostoHoraLaboral = costoMensualColaborador / horasBase;
            res.CostoHoraFijoVariable = costosFijosVariablesMes / horasBase;
            res.CostoOperativoPorHora = res.CostoHoraLaboral + res.CostoHoraFijoVariable;
            res.MargenObjetivo = margenObjetivo;

            // 2. Operaciones y tiempos estándar (hoja LLENAR + Estándares)
            var cantidadesPorCodigo = (solicitud.Operaciones ?? new List<OperacionCantidadInputDto>())
                .Where(o => !string.IsNullOrWhiteSpace(o.CodigoOperacion))
                .GroupBy(o => o.CodigoOperacion.Trim().ToUpperInvariant())
                .ToDictionary(g => g.Key, g => Math.Max(0, g.First().CantidadMensual));

            // Reglas de dependencia automática exactas de la hoja LLENAR:
            // C9 = +C7 (Cobros clientes = Emisión facturas de venta)
            // C12 = +C10 (Registro de pagos = Ingreso facturas de compra)
            // C16 = +C11 (Revisión retenciones = Revisión facturas de compra)
            AplicarDependenciaAutomatica(cantidadesPorCodigo, "INT_VTA_REGISTRO_COBROS", "INT_VTA_EMISION_FACT");
            AplicarDependenciaAutomatica(cantidadesPorCodigo, "INT_COM_REGISTRO_PAGOS", "INT_COM_INGRESO_FACT");
            AplicarDependenciaAutomatica(cantidadesPorCodigo, "SUP_RET_REVISION", "SUP_COM_REVISION_FACT");

            var operacionesModalidad = (catalogoOperaciones ?? new List<OperacionMcDto>())
                .Where(o => string.Equals(o.Modalidad, res.Modalidad, StringComparison.OrdinalIgnoreCase))
                .OrderBy(o => o.Orden)
                .ToList();

            decimal totalMinutos = 0m;
            foreach (var op in operacionesModalidad)
            {
                string codUpper = (op.Codigo ?? string.Empty).Trim().ToUpperInvariant();
                int cantidad = 0;
                cantidadesPorCodigo.TryGetValue(codUpper, out cantidad);

                string origenAuto = ObtenerOrigenDependencia(codUpper);
                bool esAuto = op.EsAutomatica || !string.IsNullOrEmpty(origenAuto);

                if (cantidad > 0 && (!op.TieneEstandarAprobado || !op.TiempoEstandarMin.HasValue))
                {
                    res.Alertas.Add(string.Format(
                        CultureInfo.InvariantCulture,
                        "La operación '{0}' ({1} unid.) no cuenta con tiempo estándar aprobado en el Excel.",
                        op.Nombre, cantidad));
                }

                decimal minutos = (op.TieneEstandarAprobado && op.TiempoEstandarMin.HasValue)
                    ? cantidad * op.TiempoEstandarMin.Value
                    : 0m;
                decimal horas = minutos / 60m;

                totalMinutos += minutos;

                res.Operaciones.Add(new OperacionCalculadaMcDto
                {
                    CodigoOperacion = op.Codigo,
                    Categoria = op.Categoria,
                    Nombre = op.Nombre,
                    CantidadMensual = cantidad,
                    TiempoEstandarMin = op.TiempoEstandarMin,
                    TieneEstandarAprobado = op.TieneEstandarAprobado,
                    PendienteAprobacion = op.PendienteAprobacion,
                    EsAutomatica = esAuto,
                    CodigoOrigen = !string.IsNullOrEmpty(op.CodigoOrigen) ? op.CodigoOrigen : origenAuto,
                    MinutosTotales = Math.Round(minutos, 2, MidpointRounding.AwayFromZero),
                    HorasTotales = Math.Round(horas, 4, MidpointRounding.AwayFromZero)
                });
            }

            res.TotalMinutos = Math.Round(totalMinutos, 2, MidpointRounding.AwayFromZero);
            decimal totalHorasExactas = totalMinutos / 60m;
            res.TotalHoras = Math.Round(totalHorasExactas, 2, MidpointRounding.AwayFromZero);

            foreach (var opCalc in res.Operaciones)
            {
                opCalc.PorcentajeTiempo = totalHorasExactas > 0m
                    ? Math.Round((opCalc.HorasTotales / totalHorasExactas) * 100m, 1, MidpointRounding.AwayFromZero)
                    : 0m;
            }

            // 3. Costos operativos y recargos (hoja COTIZADOR MANEJO)
            decimal costoHoraTotal = res.CostoHoraLaboral + res.CostoHoraFijoVariable;
            decimal costoLaboralExacto = res.CostoHoraLaboral * totalHorasExactas;
            decimal costoFijoVarExacto = res.CostoHoraFijoVariable * totalHorasExactas;
            decimal costoOperativoExacto = costoHoraTotal * totalHorasExactas;

            res.CostoLaboralTotal = Math.Round(costoLaboralExacto, 2, MidpointRounding.AwayFromZero);
            res.CostoFijoVariableTotal = Math.Round(costoFijoVarExacto, 2, MidpointRounding.AwayFromZero);
            res.CostoOperativo = Math.Round(costoOperativoExacto, 2, MidpointRounding.AwayFromZero);

            res.PorcentajeRecargoBienes = res.TipoEmpresa == "BIENES" ? recargoBienesPct : 0m;
            res.PorcentajeRecargoRetencion = res.EsAgenteRetencion ? recargoRetencionPct : 0m;

            decimal recargoBienesExacto = costoOperativoExacto * res.PorcentajeRecargoBienes;
            decimal recargoRetencionExacto = costoOperativoExacto * res.PorcentajeRecargoRetencion;

            res.RecargoBienes = Math.Round(recargoBienesExacto, 2, MidpointRounding.AwayFromZero);
            res.RecargoRetencion = Math.Round(recargoRetencionExacto, 2, MidpointRounding.AwayFromZero);
            res.TotalRecargos = Math.Round(recargoBienesExacto + recargoRetencionExacto, 2, MidpointRounding.AwayFromZero);

            // Fórmula Excel: Honorario = (CostoOperativo + RecargoBienes + RecargoRetencion) / (1 - Margen)
            decimal baseConRecargos = costoOperativoExacto + recargoBienesExacto + recargoRetencionExacto;
            decimal honorarioExacto = baseConRecargos / (1m - margenObjetivo);

            res.HonorarioMensualSugerido = Math.Round(honorarioExacto, 2, MidpointRounding.AwayFromZero);
            res.GananciaEstimada = Math.Round(res.HonorarioMensualSugerido - (res.CostoOperativo + res.TotalRecargos), 2, MidpointRounding.AwayFromZero);
            res.MargenReal = res.HonorarioMensualSugerido > 0m
                ? Math.Round(res.GananciaEstimada / res.HonorarioMensualSugerido, 4, MidpointRounding.AwayFromZero)
                : 0m;
            res.TarifaImplicitaHora = totalHorasExactas > 0m
                ? Math.Round(res.HonorarioMensualSugerido / totalHorasExactas, 2, MidpointRounding.AwayFromZero)
                : 0m;

            // Distribución por las 13 categorías originales (orden exacto de COTIZADOR MANEJO)
            string[] ordenCategorias =
            {
                "VENTAS", "COMPRAS", "RETENCIONES", "CONCILIACIÓN BANCARIA",
                "NÓMINA", "DECLARACIONES TRIBUTARIAS", "REUNION MENSUAL",
                "GENERACION DE BALANCES", "LIQUIDACION DE VIAJES",
                "PAGOS Cash Management Produbanco", "ACTIVOS FIJOS", "CAJA CHICA",
                "CONCILIACIÓN BANCARIA TARJETA"
            };
            var mapaCat = res.Operaciones
                .GroupBy(o => (o.Categoria ?? string.Empty).Trim())
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.OrdinalIgnoreCase);

            foreach (string cat in ordenCategorias)
            {
                List<OperacionCalculadaMcDto> opsCat;
                decimal minCat = mapaCat.TryGetValue(cat, out opsCat) ? opsCat.Sum(x => x.MinutosTotales) : 0m;
                decimal horasExactasCat = minCat / 60m;
                res.Categorias.Add(new CategoriaResumenMcDto
                {
                    Categoria = cat,
                    HorasMensuales = Math.Round(horasExactasCat, 2, MidpointRounding.AwayFromZero),
                    PorcentajeTiempo = totalHorasExactas > 0m
                        ? Math.Round((horasExactasCat / totalHorasExactas) * 100m, 1, MidpointRounding.AwayFromZero)
                        : 0m,
                    CostoAsociado = Math.Round(horasExactasCat * costoHoraTotal, 2, MidpointRounding.AwayFromZero)
                });
            }

            if (totalHorasExactas > 0m && res.Categorias.Count > 0)
            {
                var mayorCat = res.Categorias.OrderByDescending(c => c.HorasMensuales).First();
                decimal diffPct = 100.0m - res.Categorias.Sum(c => c.PorcentajeTiempo);
                if (diffPct != 0m)
                    mayorCat.PorcentajeTiempo = Math.Round(mayorCat.PorcentajeTiempo + diffPct, 1, MidpointRounding.AwayFromZero);

                decimal diffCosto = res.CostoOperativo - res.Categorias.Sum(c => c.CostoAsociado);
                if (diffCosto != 0m)
                    mayorCat.CostoAsociado = Math.Round(mayorCat.CostoAsociado + diffCosto, 2, MidpointRounding.AwayFromZero);
            }

            // 4. Diagnóstico de rentabilidad (regla celda C42 del Excel)
            if (res.HonorarioMensualSugerido <= 0m)
            {
                res.DiagnosticoPrecio = "SIN OPERACIONES COTIZADAS";
            }
            else if (res.MargenReal < 0m)
            {
                res.DiagnosticoPrecio = "PRECIO INSUFICIENTE: genera pérdida";
                res.Alertas.Add("Alerta crítica: el precio calculado genera pérdida (margen negativo).");
            }
            else if (res.MargenReal < 0.30m)
            {
                res.DiagnosticoPrecio = "MARGEN BAJO: inferior al 30% esperado";
                res.Alertas.Add("El margen real es inferior al 30% esperado por el modelo.");
            }
            else
            {
                res.DiagnosticoPrecio = "PRECIO ADECUADO";
            }

            // Manejo Contable es independiente de Otros Servicios Contables:
            // no se incorporan ni suman servicios adicionales al honorario ni al resumen comercial.
            res.TotalServiciosMensuales = 0m;
            res.TotalServiciosAnuales = 0m;
            res.TotalServiciosPuntuales = 0m;
            res.TotalMensualConAdicionales = res.HonorarioMensualSugerido;

            return res;
        }

        /// <summary>
        /// Calculadora independiente de Otros Servicios Contables (carácter informativo/referencial).
        /// No interviene en el cotizador de Manejo Contable.
        /// </summary>
        public static List<ServicioAdicionalCalculadoDto> CalcularOtrosServiciosIndependiente(
            IList<ServicioAdicionalInputDto> inputsServicios,
            IList<ServicioAdicionalMcDto> catalogoServicios,
            decimal tarifaMensualReferenciaCierre = 0m)
        {
            var dummySol = new CotizacionMcSolicitudDto
            {
                ServiciosAdicionales = (inputsServicios ?? new List<ServicioAdicionalInputDto>()).ToList()
            };
            var dummyRes = new CotizacionMcResultadoDto
            {
                HonorarioMensualSugerido = Math.Max(0m, tarifaMensualReferenciaCierre)
            };
            CalcularServiciosAdicionales(dummySol, catalogoServicios, dummyRes);
            return dummyRes.ServiciosAdicionales;
        }

        private static void CalcularServiciosAdicionales(
            CotizacionMcSolicitudDto solicitud,
            IList<ServicioAdicionalMcDto> catalogoServicios,
            CotizacionMcResultadoDto res)
        {
            var inputs = (solicitud.ServiciosAdicionales ?? new List<ServicioAdicionalInputDto>())
                .Where(s => s.Seleccionado && !string.IsNullOrWhiteSpace(s.CodigoServicio))
                .ToDictionary(s => s.CodigoServicio.Trim().ToUpperInvariant(), s => s);

            foreach (var srv in (catalogoServicios ?? new List<ServicioAdicionalMcDto>()).OrderBy(s => s.Orden))
            {
                ServicioAdicionalInputDto inp;
                if (!inputs.TryGetValue((srv.Codigo ?? string.Empty).Trim().ToUpperInvariant(), out inp))
                    continue;

                int cantidad = Math.Max(1, inp.Cantidad);
                string param = (inp.ParametroEntrada ?? string.Empty).Trim();
                decimal unitario = 0m;
                string obs = srv.Observacion;

                switch ((srv.TipoCalculo ?? string.Empty).Trim().ToUpperInvariant())
                {
                    case "FORMULA_ATS":
                        int movAts = ParseEnteroNoNegativo(param);
                        unitario = movAts <= 10 ? 20m : ((movAts - 10) * 0.8m) + 20m;
                        param = movAts.ToString(CultureInfo.InvariantCulture) + " mov.";
                        break;

                    case "FORMULA_RETENCION":
                        int movRet = ParseEnteroNoNegativo(param);
                        unitario = Math.Max(20m, movRet * 0.50m);
                        param = movRet.ToString(CultureInfo.InvariantCulture) + " ret.";
                        break;

                    case "RANGO_SOCIOS_REBEFICS":
                        unitario = TarifaRebefics(param);
                        break;

                    case "RANGO_SOCIOS_ADI":
                        unitario = TarifaAdi(param);
                        break;

                    case "CIERRE_ANIO":
                        if (string.Equals(param, "CERO", StringComparison.OrdinalIgnoreCase))
                            unitario = 150m;
                        else if (string.Equals(param, "MOVIMIENTO_MAYOR_200", StringComparison.OrdinalIgnoreCase))
                            unitario = Math.Max(200m, res.HonorarioMensualSugerido);
                        else
                            unitario = 200m;
                        break;

                    default:
                        unitario = srv.TarifaBase;
                        break;
                }

                unitario = Math.Round(unitario, 2, MidpointRounding.AwayFromZero);
                decimal total = Math.Round(unitario * cantidad, 2, MidpointRounding.AwayFromZero);

                res.ServiciosAdicionales.Add(new ServicioAdicionalCalculadoDto
                {
                    CodigoServicio = srv.Codigo,
                    Nombre = srv.Nombre,
                    Periodicidad = srv.Periodicidad,
                    ParametroEntrada = param,
                    Cantidad = cantidad,
                    ValorUnitario = unitario,
                    ValorTotal = total,
                    Observacion = obs
                });

                if (string.Equals(srv.Periodicidad, "MENSUAL", StringComparison.OrdinalIgnoreCase))
                    res.TotalServiciosMensuales += total;
                else if (string.Equals(srv.Periodicidad, "ANUAL", StringComparison.OrdinalIgnoreCase))
                    res.TotalServiciosAnuales += total;
                else
                    res.TotalServiciosPuntuales += total;
            }

            res.TotalServiciosMensuales = Math.Round(res.TotalServiciosMensuales, 2, MidpointRounding.AwayFromZero);
            res.TotalServiciosAnuales = Math.Round(res.TotalServiciosAnuales, 2, MidpointRounding.AwayFromZero);
            res.TotalServiciosPuntuales = Math.Round(res.TotalServiciosPuntuales, 2, MidpointRounding.AwayFromZero);
            res.TotalMensualConAdicionales = Math.Round(res.HonorarioMensualSugerido + res.TotalServiciosMensuales, 2, MidpointRounding.AwayFromZero);
        }

        private static decimal TarifaRebefics(string rango)
        {
            switch ((rango ?? string.Empty).Trim())
            {
                case "1": return 30m;
                case "2-5": return 40m;
                case "6-10": return 80m;
                case "11-15": return 160m;
                case "16-20": return 320m;
                default: return 30m;
            }
        }

        private static decimal TarifaAdi(string rango)
        {
            switch ((rango ?? string.Empty).Trim())
            {
                case "0": return 20m;
                case "1-5": return 40m;
                case "6-10": return 80m;
                case "11-15": return 160m;
                case "16-20": return 320m;
                default: return 20m;
            }
        }

        private static int ParseEnteroNoNegativo(string texto)
        {
            int v;
            return int.TryParse(texto, out v) && v > 0 ? v : 0;
        }

        private static decimal ObtenerParametro(
            IDictionary<string, decimal> mapa,
            string codigo,
            decimal respaldo,
            ICollection<string> alertas,
            bool critico)
        {
            decimal valor;
            if (mapa.TryGetValue(codigo, out valor))
                return valor;

            if (critico)
                alertas.Add("Parámetro '" + codigo + "' no encontrado en configuración; se usó el valor base del Excel.");

            return respaldo;
        }

        private static void AplicarDependenciaAutomatica(IDictionary<string, int> cantidades, string codigoDestino, string codigoOrigen)
        {
            int valorOrigen = 0;
            cantidades.TryGetValue(codigoOrigen, out valorOrigen);
            cantidades[codigoDestino] = valorOrigen;
        }

        private static string ObtenerOrigenDependencia(string codigoUpper)
        {
            switch (codigoUpper)
            {
                case "INT_VTA_REGISTRO_COBROS": return "INT_VTA_EMISION_FACT";
                case "INT_COM_REGISTRO_PAGOS": return "INT_COM_INGRESO_FACT";
                case "SUP_RET_REVISION": return "SUP_COM_REVISION_FACT";
                default: return null;
            }
        }

        public static string NormalizarModalidad(string modalidad)
        {
            return string.Equals((modalidad ?? string.Empty).Trim(), ModalidadesManejoContable.Supervision, StringComparison.OrdinalIgnoreCase)
                ? ModalidadesManejoContable.Supervision
                : ModalidadesManejoContable.Integral;
        }

        public static string NormalizarTipoEmpresa(string tipoEmpresa)
        {
            return string.Equals((tipoEmpresa ?? string.Empty).Trim(), "BIENES", StringComparison.OrdinalIgnoreCase)
                ? "BIENES"
                : "SERVICIOS";
        }
    }
}
