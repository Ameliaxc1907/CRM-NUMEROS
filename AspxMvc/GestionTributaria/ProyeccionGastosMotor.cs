using System;

namespace AspxMvc.GestionTributaria
{
    public static class ProyeccionGastosMotor
    {
        public sealed class Parametros
        {
            public int Id { get; set; }
            public int AnioFiscal { get; set; }
            public string Version { get; set; }
            public decimal CanastaEnero { get; set; }
            public decimal PorcentajeRebaja { get; set; }
            public int Factor0Cargas { get; set; }
            public int Factor1Carga { get; set; }
            public int Factor2Cargas { get; set; }
            public int Factor3Cargas { get; set; }
            public int Factor4Cargas { get; set; }
            public int Factor5OMas { get; set; }
            public int FactorCondicionEspecial { get; set; }
        }

        public sealed class Entrada
        {
            public int AnioFiscal { get; set; }
            public decimal IngresoEsteEmpleador { get; set; }
            public decimal IngresoOtrosEmpleadores { get; set; }
            public decimal GastoVivienda { get; set; }
            public decimal GastoEducacionArteCultura { get; set; }
            public decimal GastoSalud { get; set; }
            public decimal GastoVestimenta { get; set; }
            public decimal GastoAlimentacion { get; set; }
            public decimal GastoTurismo { get; set; }
            public int NumeroCargas { get; set; }
            public bool CondicionEspecial { get; set; }
        }

        public sealed class Resultado
        {
            public decimal TotalIngresos { get; set; }
            public decimal TotalGastos { get; set; }
            public int NumeroCanastas { get; set; }
            public decimal LimiteGastos { get; set; }
            public decimal BaseRebaja { get; set; }
            public decimal Rebaja { get; set; }
        }

        public static Resultado Calcular(Entrada entrada, Parametros parametros)
        {
            if (entrada == null || parametros == null || entrada.AnioFiscal != parametros.AnioFiscal ||
                parametros.CanastaEnero <= 0 || parametros.PorcentajeRebaja <= 0 || parametros.PorcentajeRebaja > 1)
                throw new InvalidOperationException("No existe una configuración válida para el ejercicio fiscal del caso.");
            if (entrada.NumeroCargas < 0 || entrada.IngresoEsteEmpleador < 0 || entrada.IngresoOtrosEmpleadores < 0 ||
                entrada.GastoVivienda < 0 || entrada.GastoEducacionArteCultura < 0 || entrada.GastoSalud < 0 ||
                entrada.GastoVestimenta < 0 || entrada.GastoAlimentacion < 0 || entrada.GastoTurismo < 0)
                throw new InvalidOperationException("Los ingresos, gastos y cargas no pueden ser negativos.");

            int factor = entrada.CondicionEspecial ? parametros.FactorCondicionEspecial :
                entrada.NumeroCargas == 0 ? parametros.Factor0Cargas :
                entrada.NumeroCargas == 1 ? parametros.Factor1Carga :
                entrada.NumeroCargas == 2 ? parametros.Factor2Cargas :
                entrada.NumeroCargas == 3 ? parametros.Factor3Cargas :
                entrada.NumeroCargas == 4 ? parametros.Factor4Cargas : parametros.Factor5OMas;
            if (factor <= 0) throw new InvalidOperationException("El factor de canastas del ejercicio no es válido.");

            decimal ingresos = entrada.IngresoEsteEmpleador + entrada.IngresoOtrosEmpleadores;
            decimal gastos = entrada.GastoVivienda + entrada.GastoEducacionArteCultura + entrada.GastoSalud +
                entrada.GastoVestimenta + entrada.GastoAlimentacion + entrada.GastoTurismo;
            decimal limite = parametros.CanastaEnero * factor;
            decimal baseRebaja = Math.Min(gastos, limite);
            return new Resultado
            {
                TotalIngresos = Decimal.Round(ingresos, 2, MidpointRounding.AwayFromZero),
                TotalGastos = Decimal.Round(gastos, 2, MidpointRounding.AwayFromZero),
                NumeroCanastas = factor,
                LimiteGastos = Decimal.Round(limite, 2, MidpointRounding.AwayFromZero),
                BaseRebaja = Decimal.Round(baseRebaja, 2, MidpointRounding.AwayFromZero),
                Rebaja = Decimal.Round(baseRebaja * parametros.PorcentajeRebaja, 2, MidpointRounding.AwayFromZero)
            };
        }
    }
}
