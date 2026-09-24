using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    // Una sola fuente de importes para cálculo, rol individual y rol general.
    public static class NominaMotor
    {
        public const string Version = "NOMINA-1.0";

        public sealed class Configuracion
        {
            public int Id { get; set; }
            public DateTime Desde { get; set; }
            public DateTime FechaIngreso { get; set; }
            public DateTime? Hasta { get; set; }
            public DateTime? FechaSalida { get; set; }
            public decimal SueldoAplicable { get; set; }
            public decimal HorasSemanales { get; set; }
            public bool AfiliadoIess { get; set; }
            public bool? OtroEmpleadorTiempoCompleto { get; set; }
            public decimal? BaseMinimaIessOcupacional { get; set; }
            public string ModalidadD13 { get; set; }
            public string ModalidadD14 { get; set; }
            public string ModalidadFondo { get; set; }
            public string RegionD14 { get; set; }
        }

        public sealed class Novedad
        {
            public string Concepto, Naturaleza, Detalle, Referencia;
            public DateTime? FechaAplicacion;
            public decimal? Cantidad, Horas, Dias, Importe, DiasAusencia,
                DiasConfirmadosRemunerados, DiasCubiertosIess, ValorConfirmado;
        }

        public sealed class Parametro
        {
            public int Id { get; set; }
            public string Clave { get; set; }
            public string Version { get; set; }
            public string Fuente { get; set; }
            public decimal Valor { get; set; }
        }

        public sealed class Linea
        {
            public int Numero;
            public string Concepto, Tipo, Regla, VersionRegla, Detalle;
            public decimal? Cantidad, Base, Tasa;
            public decimal Importe;
            public bool AfectaIess, AfectaD13, AfectaD14, AfectaFondo;
            public int? ParametroId;
        }

        public sealed class Resultado
        {
            public List<Linea> Lineas = new List<Linea>();
            public decimal DiasComputables { get; set; }
            public decimal DiasRemunerados { get; set; }
            public decimal DiasAusencia { get; set; }
            public decimal Ingresos { get { return Lineas.Where(x => x.Tipo == "INGRESO").Sum(x => x.Importe); } }
            public decimal Egresos { get { return Lineas.Where(x => x.Tipo == "EGRESO").Sum(x => x.Importe); } }
            public decimal Liquido { get { return Ingresos - Egresos; } }
        }

        private static decimal Dinero(decimal n) { return Math.Round(n, 2, MidpointRounding.AwayFromZero); }

        private sealed class Tramo
        {
            public Configuracion Config;
            public DateTime Desde, Hasta;
            public decimal Dias, DiasAusencia, DiasPagadosConfirmados;
        }

        public static Resultado Calcular(int anio, int mes, IList<Configuracion> configuraciones,
            IList<Novedad> novedades, IDictionary<string, Parametro> parametros)
        {
            if (anio < 2000 || anio > 2200 || mes < 1 || mes > 12)
                throw new InvalidOperationException("El período de nómina no es válido.");
            if (configuraciones == null || configuraciones.Count == 0)
                throw new InvalidOperationException("El trabajador no tiene configuración vigente para este período.");
            if (novedades == null) novedades = new List<Novedad>();
            if (parametros == null) parametros = new Dictionary<string, Parametro>();
            DateTime inicio = new DateTime(anio, mes, 1);
            DateTime fin = inicio.AddMonths(1);
            var tramos = configuraciones.OrderBy(x => x.Desde).ToList();
            for (int i = 0; i < tramos.Count; i++)
            {
                var c = tramos[i];
                if (c.SueldoAplicable <= 0 || c.HorasSemanales <= 0)
                    throw new InvalidOperationException("Revise sueldo y jornada de la configuración vigente.");
                if (i > 0 && (!tramos[i - 1].Hasta.HasValue || tramos[i - 1].Hasta.Value > c.Desde))
                    throw new InvalidOperationException("Existen configuraciones laborales solapadas.");
            }
            if (tramos.Select(c => c.AfiliadoIess + "|" + c.ModalidadD13 + "|" + c.ModalidadD14 + "|" + c.ModalidadFondo).Distinct().Count() > 1)
                throw new InvalidOperationException("Cambió la modalidad IESS, décimos o fondo dentro del mes; se requiere una regla de distribución confirmada antes de calcular.");
            foreach (var n in novedades)
                if (n.FechaAplicacion.HasValue && (n.FechaAplicacion.Value < inicio || n.FechaAplicacion.Value >= fin))
                    throw new InvalidOperationException("La fecha de aplicación de una novedad no corresponde al mes.");

            Parametro pHoras = Requerir(parametros, "HORAS_MENSUALES_POR_HORA_SEMANAL");
            Parametro pD13 = Requerir(parametros, "DIVISOR_DECIMOS");
            Parametro pIessPersonal = Requerir(parametros, "IESS_PERSONAL_PRIVADO");
            Parametro pIessPatronal = Requerir(parametros, "IESS_PATRONAL_PRIVADO");
            Parametro pSbu = Requerir(parametros, "SBU");
            Parametro pJornada = Requerir(parametros, "HORAS_SEMANA_COMPLETA");
            Parametro pH50 = Requerir(parametros, "FACTOR_HORA_50");
            Parametro pH100 = Requerir(parametros, "FACTOR_HORA_100");
            ValidarPositivo(pHoras, pD13, pSbu, pJornada, pH50, pH100);
            if (tramos.Any(c => c.HorasSemanales > pJornada.Valor))
                throw new InvalidOperationException("La jornada configurada supera la jornada completa vigente.");
            if (pIessPersonal.Valor < 0m || pIessPersonal.Valor > 1m ||
                pIessPatronal.Valor < 0m || pIessPatronal.Valor > 1m)
                throw new InvalidOperationException("Revise las tasas IESS configuradas.");
            var r = new Resultado();
            decimal diasCalendario = (decimal)(fin - inicio).TotalDays;
            var segmentos = new List<Tramo>();
            foreach (var c in tramos)
            {
                DateTime desde = Max(inicio, c.Desde, c.FechaIngreso);
                DateTime hasta = Min(fin, c.Hasta ?? fin, c.FechaSalida.HasValue ? c.FechaSalida.Value.AddDays(1) : fin);
                if (hasta > desde) segmentos.Add(new Tramo { Config = c, Desde = desde, Hasta = hasta,
                    Dias = (decimal)(hasta - desde).TotalDays });
            }
            decimal diasActivos = segmentos.Sum(s => s.Dias);
            if (diasActivos <= 0 || diasActivos > diasCalendario)
                throw new InvalidOperationException("La vigencia del trabajador no cubre correctamente el mes.");
            var ausenciasMes = novedades.Where(n => n.Concepto == "AUSENCIA" || n.Concepto == "PERMISO_MEDICO").ToList();
            if (ausenciasMes.Count > 1 && ausenciasMes.Any(n => !n.FechaAplicacion.HasValue))
                throw new InvalidOperationException("Feche las ausencias y permisos médicos para evitar descontar el mismo día dos veces.");
            var intervalosAusencia = new List<Tuple<DateTime, DateTime>>();
            foreach (var n in ausenciasMes)
            {
                decimal dias = n.DiasAusencia ?? n.Dias ?? 0m;
                decimal confirmados = n.Concepto == "PERMISO_MEDICO" ? n.DiasConfirmadosRemunerados ?? 0m : 0m;
                if (dias < 0m || confirmados < 0m || confirmados > dias ||
                    (n.DiasCubiertosIess ?? 0m) < 0m || (n.DiasCubiertosIess ?? 0m) > dias ||
                    (n.ValorConfirmado ?? 0m) < 0m)
                    throw new InvalidOperationException("Los días de ausencia o permiso médico no son válidos.");
                Tramo tramo;
                if (segmentos.Count == 1) tramo = segmentos[0];
                else
                {
                    if (!n.FechaAplicacion.HasValue)
                        throw new InvalidOperationException("Feche cada ausencia o permiso médico cuando hay más de una vigencia en el mes.");
                    tramo = segmentos.FirstOrDefault(s => n.FechaAplicacion.Value >= s.Desde && n.FechaAplicacion.Value < s.Hasta);
                    if (tramo == null) throw new InvalidOperationException("La ausencia no corresponde a una vigencia activa.");
                }
                if (n.FechaAplicacion.HasValue)
                {
                    DateTime desdeAusencia = n.FechaAplicacion.Value.Date;
                    DateTime hastaAusencia = desdeAusencia.AddTicks((long)(dias * TimeSpan.TicksPerDay));
                    if (desdeAusencia < tramo.Desde || hastaAusencia > tramo.Hasta)
                        throw new InvalidOperationException("La ausencia atraviesa una vigencia; divídala en novedades fechadas por tramo.");
                    if (intervalosAusencia.Any(x => desdeAusencia < x.Item2 && hastaAusencia > x.Item1))
                        throw new InvalidOperationException("Dos ausencias o permisos médicos cubren el mismo día.");
                    intervalosAusencia.Add(Tuple.Create(desdeAusencia, hastaAusencia));
                }
                tramo.DiasAusencia += dias;
                tramo.DiasPagadosConfirmados += confirmados;
            }
            if (segmentos.Any(s => s.DiasAusencia > s.Dias))
                throw new InvalidOperationException("Las ausencias exceden los días activos de una vigencia.");
            decimal ausencias = segmentos.Sum(s => s.DiasAusencia);
            decimal noPagados = ausencias - segmentos.Sum(s => s.DiasPagadosConfirmados);
            decimal baseSueldo = 0m;
            decimal proporcionD14 = 0m;
            decimal proporcionFondo = 0m;
            foreach (var s in segmentos)
            {
                var c = s.Config;
                decimal pagados = s.Dias - s.DiasAusencia + s.DiasPagadosConfirmados;
                // SueldoAplicable ya incorpora la jornada parcial; no se sustituye por sueldo completo.
                baseSueldo += c.SueldoAplicable * pagados / diasCalendario;
                proporcionD14 += (c.HorasSemanales / pJornada.Valor) * pagados / diasCalendario;
                DateTime derechoFondo = c.FechaIngreso.AddYears(1);
                if (s.Hasta > derechoFondo)
                    proporcionFondo += (decimal)(s.Hasta - Max(s.Desde, derechoFondo)).TotalDays / diasCalendario;
            }
            r.DiasComputables = diasActivos;
            r.DiasRemunerados = diasActivos - noPagados;
            r.DiasAusencia = ausencias;
            decimal sueldo = Dinero(baseSueldo);
            Agregar(r, "SUELDO", "INGRESO", sueldo, "SUELDO_APLICABLE", null, true, true, false, true,
                diasActivos - noPagados, baseSueldo, null, "Sueldo según vigencia y días remunerados");

            var actual = segmentos.Last().Config;
            foreach (var n in novedades)
            {
                decimal valor = n.Importe ?? 0m;
                if (valor < 0 || (n.Horas ?? 0m) < 0 || (n.Dias ?? 0m) < 0)
                    throw new InvalidOperationException("Las novedades no aceptan valores negativos.");
                switch (n.Concepto)
                {
                    case "COMISION":
                        Agregar(r, n.Concepto, "INGRESO", valor, "COMISION_CONFIRMADA", null, true, true, false, true); break;
                    case "BONO":
                        if (n.Naturaleza != "REMUNERATIVO" && n.Naturaleza != "NO_REMUNERATIVO")
                            throw new InvalidOperationException("Clasifique la naturaleza del bono.");
                        bool remunerativo = n.Naturaleza == "REMUNERATIVO";
                        Agregar(r, n.Concepto, "INGRESO", valor, "BONO_" + n.Naturaleza, null, remunerativo, remunerativo, false, remunerativo); break;
                    case "ALIMENTACION":
                        if (n.Naturaleza == "REMUNERACION")
                            Agregar(r, n.Concepto, "INGRESO", valor, "ALIMENTACION_REMUNERACION", null, true, true, false, true);
                        else if (n.Naturaleza == "REEMBOLSO")
                            Agregar(r, n.Concepto, "INGRESO", valor, "ALIMENTACION_REEMBOLSO", null, false, false, false, false);
                        else if (n.Naturaleza == "ESPECIE_TERCERO")
                            Agregar(r, n.Concepto, "INFORMATIVO", valor, "ALIMENTACION_ESPECIE", null, false, false, false, false);
                        else throw new InvalidOperationException("Clasifique la naturaleza de alimentación.");
                        break;
                    case "HORA_50": case "HORA_100":
                        var factor = n.Concepto == "HORA_50" ? pH50 : pH100;
                        decimal horas = n.Horas ?? 0m;
                        Tramo tramoHora;
                        if (segmentos.Count == 1) tramoHora = segmentos[0];
                        else
                        {
                            if (!n.FechaAplicacion.HasValue)
                                throw new InvalidOperationException("Feche las horas extra cuando hay más de una vigencia en el mes.");
                            tramoHora = segmentos.FirstOrDefault(s => n.FechaAplicacion.Value >= s.Desde && n.FechaAplicacion.Value < s.Hasta);
                            if (tramoHora == null)
                                throw new InvalidOperationException("Las horas extra no corresponden a una vigencia activa.");
                        }
                        if (n.FechaAplicacion.HasValue &&
                            (n.FechaAplicacion.Value < tramoHora.Desde || n.FechaAplicacion.Value >= tramoHora.Hasta))
                            throw new InvalidOperationException("Las horas extra no corresponden a los días activos del trabajador.");
                        decimal divisor = tramoHora.Config.HorasSemanales * pHoras.Valor;
                        Agregar(r, n.Concepto, "INGRESO", Dinero(tramoHora.Config.SueldoAplicable / divisor * factor.Valor * horas),
                            "HORA_EXTRA_CONFIGURADA", factor, true, true, false, true, horas, tramoHora.Config.SueldoAplicable / divisor, factor.Valor);
                        break;
                    case "HORA_25":
                        Agregar(r, n.Concepto, "INFORMATIVO", 0m, "PENDIENTE_DE_DEFINICION", null, false, false, false, false); break;
                    case "ANTICIPO": case "PRESTAMO_HIPOTECARIO": case "PRESTAMO_QUIROGRAFARIO":
                    case "OTRO_DESCUENTO": case "IMPUESTO_RENTA": case "RETENCION_JUDICIAL":
                        Agregar(r, n.Concepto, "EGRESO", valor, "DESCUENTO_CONFIRMADO", null, false, false, false, false); break;
                    case "AUSENCIA": break; // Ya se descontó una sola vez al calcular el sueldo.
                    case "PERMISO_MEDICO":
                        Agregar(r, n.Concepto, "INFORMATIVO", n.ValorConfirmado ?? 0m,
                            "VALOR_MEDICO_CONFIRMADO_NO_PAGADO_EN_ROL", null, false, false, false, false,
                            n.DiasCubiertosIess, null, null, n.Referencia); break;
                    default: throw new InvalidOperationException("Concepto de novedad no admitido: " + n.Concepto);
                }
            }
            decimal baseIess = r.Lineas.Where(x => x.AfectaIess).Sum(x => x.Importe);
            decimal baseD13 = r.Lineas.Where(x => x.AfectaD13).Sum(x => x.Importe);
            decimal baseFondo = r.Lineas.Where(x => x.AfectaFondo).Sum(x => x.Importe);
            bool parcialAfiliado = segmentos.Any(s => s.Config.AfiliadoIess && s.Config.HorasSemanales < pJornada.Valor);
            if (parcialAfiliado && segmentos.Any(s => s.Config.HorasSemanales == pJornada.Valor))
                throw new InvalidOperationException("El cambio entre jornada parcial y completa dentro del mes requiere revisión individual del IESS.");
            decimal baseMinimaAportacion = segmentos.Sum(s =>
                pSbu.Valor * s.Config.HorasSemanales / pJornada.Valor *
                (s.Dias - s.DiasAusencia + s.DiasPagadosConfirmados) / diasCalendario);
            if (actual.AfiliadoIess && baseIess < Dinero(baseMinimaAportacion))
                throw new InvalidOperationException("La base IESS es inferior al mínimo proporcional al SBU, jornada y días remunerados.");
            if (actual.AfiliadoIess)
            {
                Agregar(r, "IESS_PERSONAL", "EGRESO", Dinero(baseIess * pIessPersonal.Valor), "IESS_PERSONAL_PRIVADO", pIessPersonal,
                    false, false, false, false, null, baseIess, pIessPersonal.Valor);
                Agregar(r, "IESS_PATRONAL", "COSTO_PATRONAL", Dinero(baseIess * pIessPatronal.Valor), "IESS_PATRONAL_PRIVADO", pIessPatronal,
                    false, false, false, false, null, baseIess, pIessPatronal.Valor);
                if (parcialAfiliado)
                {
                    if (segmentos.Any(s => !s.Config.OtroEmpleadorTiempoCompleto.HasValue))
                        throw new InvalidOperationException("Confirme si existe otro empleador a tiempo completo para la jornada parcial afiliada.");
                    if (segmentos.Select(s => s.Config.OtroEmpleadorTiempoCompleto.Value).Distinct().Count() > 1)
                        throw new InvalidOperationException("Cambió la situación de otro empleador dentro del mes; revise el IESS antes de calcular.");
                    if (!actual.OtroEmpleadorTiempoCompleto.Value)
                    {
                        if (diasActivos != diasCalendario || noPagados != 0m)
                            throw new InvalidOperationException("La base de salud IESS de una jornada parcial con mes incompleto requiere revisión individual.");
                        if (segmentos.Any(s => !s.Config.BaseMinimaIessOcupacional.HasValue || s.Config.BaseMinimaIessOcupacional.Value < pSbu.Valor))
                            throw new InvalidOperationException("Confirme la base mínima IESS de la categoría ocupacional para la jornada parcial.");
                        if (segmentos.Select(s => s.Config.BaseMinimaIessOcupacional.Value).Distinct().Count() > 1)
                            throw new InvalidOperationException("Cambió la base ocupacional dentro del mes; revise el IESS antes de calcular.");
                        Parametro pSalud = Requerir(parametros, "IESS_SALUD_PARCIAL");
                        ValidarPositivo(pSalud);
                        if (pSalud.Valor > 1m) throw new InvalidOperationException("Revise la tasa de salud IESS parcial.");
                        decimal baseMinima = actual.BaseMinimaIessOcupacional.Value;
                        decimal complemento = Dinero(Math.Max(0m, baseMinima - baseIess) * pSalud.Valor);
                        Agregar(r, "IESS_SALUD_PARCIAL", "COSTO_PATRONAL", complemento,
                            "SALUD_PARCIAL_BASE_MINIMA", pSalud, false, false, false, false,
                            null, Math.Max(0m, baseMinima - baseIess), pSalud.Valor);
                    }
                }
            }
            decimal d13 = Dinero(baseD13 / pD13.Valor);
            decimal d14 = Dinero(pSbu.Valor / pD13.Valor * proporcionD14);
            Agregar(r, "D13", actual.ModalidadD13 == "MENSUAL" ? "INGRESO" : "INFORMATIVO", d13,
                actual.ModalidadD13 == "MENSUAL" ? "D13_PAGO_MENSUAL" : "D13_DEVENGADO", pD13,
                false, false, false, false, null, baseD13, 1m / pD13.Valor);
            Agregar(r, "D14", actual.ModalidadD14 == "MENSUAL" ? "INGRESO" : "INFORMATIVO", d14,
                actual.ModalidadD14 == "MENSUAL" ? "D14_PAGO_MENSUAL" : "D14_DEVENGADO", pSbu,
                false, false, false, false, null, pSbu.Valor, 1m / pD13.Valor);
            decimal fondo = Dinero(baseFondo / pD13.Valor * proporcionFondo / (diasActivos / diasCalendario));
            if (fondo > 0)
                Agregar(r, "FONDO_RESERVA", actual.ModalidadFondo == "ROL" ? "INGRESO" : "INFORMATIVO", fondo,
                    actual.ModalidadFondo == "ROL" ? "FONDO_PAGO_ROL" : "FONDO_ACUMULADO_IESS", pD13,
                    false, false, false, false, null, baseFondo, 1m / pD13.Valor);
            if (r.Liquido < 0) throw new InvalidOperationException("El líquido del trabajador es negativo; revise descuentos.");
            return r;
        }

        private static Parametro Requerir(IDictionary<string, Parametro> p, string clave)
        {
            Parametro valor;
            if (!p.TryGetValue(clave, out valor))
                throw new InvalidOperationException("No existe configuración vigente para el parámetro requerido: " + clave + ".");
            return valor;
        }
        private static void ValidarPositivo(params Parametro[] ps)
        {
            if (ps.Any(p => p.Valor <= 0m)) throw new InvalidOperationException("Un parámetro de nómina debe ser positivo.");
        }
        private static DateTime Max(params DateTime[] fechas) { return fechas.Max(); }
        private static DateTime Min(params DateTime[] fechas) { return fechas.Min(); }
        private static void Agregar(Resultado r, string concepto, string tipo, decimal importe, string regla, Parametro parametro,
            bool iess, bool d13, bool d14, bool fondo, decimal? cantidad = null, decimal? baseValor = null, decimal? tasa = null, string detalle = null)
        {
            decimal valor = Dinero(importe);
            if (valor == 0m && concepto != "HORA_25") return;
            r.Lineas.Add(new Linea { Numero = r.Lineas.Count + 1, Concepto = concepto, Tipo = tipo,
                Importe = valor, Regla = regla, VersionRegla = Version, ParametroId = parametro == null ? (int?)null : parametro.Id,
                Cantidad = cantidad, Base = baseValor, Tasa = tasa, Detalle = detalle,
                AfectaIess = iess, AfectaD13 = d13, AfectaD14 = d14, AfectaFondo = fondo });
        }
    }
}
