using System;
using System.Collections.Generic;
using System.Linq;

namespace AspxMvc.GestionTributaria
{
    public enum TipoContribuyenteRenta
    {
        Sociedad = 1,
        PersonaNatural = 2
    }

    public sealed class CasilleroRentaDefinicion
    {
        public TipoContribuyenteRenta TipoContribuyente { get; set; }
        public string TipoFormulario { get; set; }
        public string Casillero { get; set; }
        public string[] AliasCasillero { get; set; }
        public string Descripcion { get; set; }
        public string TipoDato { get; set; }
        public int AnioDesde { get; set; }
        public int? AnioHasta { get; set; }
        public bool EsCalculado { get; set; }
        public bool EsEditableAnalista { get; set; }
        public bool PendienteValidacion { get; set; }
        public string CondicionVigencia { get; set; }
        public string FuenteOficial { get; set; }
        public string[] PatronesTexto { get; set; }

        public bool EsVigenteEn(int anioFiscal)
        {
            if (anioFiscal < AnioDesde) return false;
            if (AnioHasta.HasValue && anioFiscal > AnioHasta.Value) return false;
            return true;
        }
    }

    /// <summary>
    /// Catálogo versionado de casilleros tributarios por tipo de contribuyente, formulario y ejercicio fiscal.
    /// Basado en el Formulario 101 oficial del SRI (Obligación 1021 - Sociedades).
    /// </summary>
    public static class RentaCasilleroCatalogo
    {
        private const string FuenteF101Oficial = "SRI Formulario 101 - Obligación 1021 (Declaración Impuesto a la Renta Sociedades)";

        private static readonly List<CasilleroRentaDefinicion> CatalogoSociedadesF101 = new List<CasilleroRentaDefinicion>
        {
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "849", Descripcion = "Saldo utilidad gravable (fuera de ZEDE/Zona Franca)",
                TipoDato = "MONEDA", AnioDesde = 2015, AnioHasta = null, EsCalculado = true, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Saldo\s+utilidad\s+gravable" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "850", Descripcion = "Total impuesto causado",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = true, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Total\s+impuesto\s+causado" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "851", Descripcion = "Anticipo determinado / pagado (hasta ejercicio 2019)",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = 2019, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Hasta ejercicio fiscal 2019", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Anticipo\s+determinado\s+correspondiente" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "852", Descripcion = "Rebaja del saldo del anticipo - Decreto 210 (solo 2017)",
                TipoDato = "MONEDA", AnioDesde = 2017, AnioHasta = 2017, EsCalculado = false, EsEditableAnalista = false,
                CondicionVigencia = "Aplica únicamente ejercicio 2017", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Rebaja\s+del\s+saldo\s+del\s+anticipo" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "853", Descripcion = "Anticipo reducido correspondiente al ejercicio (solo 2017)",
                TipoDato = "MONEDA", AnioDesde = 2017, AnioHasta = 2017, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Aplica únicamente ejercicio 2017", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Anticipo\s+reducido\s+correspondiente" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "854", Descripcion = "Impuesto a la Renta causado mayor al anticipo reducido",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = 2019, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Hasta ejercicio fiscal 2019", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Impuesto\s+a\s+la\s+Renta\s+causado\s+mayor\s+al\s+anticipo\s+reducido" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "063", Descripcion = "(+) Impuesto a la Renta Causado RIMPE",
                TipoDato = "MONEDA", AnioDesde = 2022, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente RIMPE (2022+)", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Impuesto\s+a\s+la\s+Renta\s+Causado\s+del\s+R[ée]gimen\s+Simplificado" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "855", Descripcion = "Crédito tributario generado por anticipo (anterior a 2010)",
                TipoDato = "MONEDA", AnioDesde = 2000, AnioHasta = 2009, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Aplica solo ejercicios anteriores a 2010", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Cr[ée]dito\s+tributario\s+generado\s+por\s+anticipo" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "856", Descripcion = "(+) Saldo del anticipo pendiente de pago (hasta 2018)",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = 2018, EsCalculado = false, EsEditableAnalista = false,
                CondicionVigencia = "Vigente hasta ejercicio 2018", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Saldo\s+del\s+anticipo\s+pendiente\s+de\s+pago" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "857", Descripcion = "(-) Retenciones en la fuente que le realizaron en el ejercicio fiscal",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Retenciones\s+en\s+la\s+fuente\s+que\s+le\s+realizaron" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "859", Descripcion = "(-) Retenciones o impuesto pagado por ingresos del exterior",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Retenciones\s+o\s+impuesto\s+pagado\s+por\s+ingresos\s+provenientes\s+del\s+exterior" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "893", Descripcion = "(-) Anticipo pagado obligatoriamente Decreto 1137 (solo 2020)",
                TipoDato = "MONEDA", AnioDesde = 2020, AnioHasta = 2020, EsCalculado = false, EsEditableAnalista = false,
                CondicionVigencia = "Aplica únicamente ejercicio 2020", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Decreto\s+1137" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "861", Descripcion = "(-) Crédito tributario de años anteriores",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Cr[ée]dito\s+tributario\s+de\s+a[ñn]os\s+anteriores" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "862", Descripcion = "(-) Crédito tributario ISD generado en el ejercicio fiscal",
                TipoDato = "MONEDA", AnioDesde = 2012, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Generado\s+en\s+el\s+ejercicio\s+fiscal\s+declarado" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "863", Descripcion = "(-) Crédito tributario ISD generado en ejercicios anteriores",
                TipoDato = "MONEDA", AnioDesde = 2012, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Generado\s+en\s+ejercicios\s+fiscales\s+anteriores" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "048", AliasCasillero = new[] { "48" },
                Descripcion = "(-) Beneficio contrato de inversión estabilidad tarifa IR (COPCI)",
                TipoDato = "MONEDA", AnioDesde = 2018, AnioHasta = null, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"contrato\s+de\s+inversi[óo]n\s+con\s+estabilidad\s+en\s+la\s+tarifa" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "865", Descripcion = "Subtotal impuesto a pagar",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Subtotal\s+impuesto\s+a\s+pagar" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "866", Descripcion = "Subtotal saldo a favor",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Subtotal\s+saldo\s+a\s+favor" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "1149", Descripcion = "(-) Crédito tributario Régimen Impositivo para Microempresas",
                TipoDato = "MONEDA", AnioDesde = 2020, AnioHasta = 2021, EsCalculado = false, EsEditableAnalista = true,
                CondicionVigencia = "Histórico Régimen Microempresas (2020-2021)", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Cr[ée]dito\s+tributario\s+del\s+R[ée]gimen\s+Impositivo\s+para\s+Microempresas" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "869", Descripcion = "Impuesto a la Renta a pagar",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Impuesto\s+a\s+la\s+Renta\s+a\s+pagar" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "870", Descripcion = "Saldo a favor contribuyente",
                TipoDato = "MONEDA", AnioDesde = 2010, AnioHasta = null, EsCalculado = true, EsEditableAnalista = false,
                CondicionVigencia = "Vigente F101", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Saldo\s+a\s+favor\s+contribuyente" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "871", Descripcion = "Anticipo calculado próximo año (Informativo)",
                TipoDato = "MONEDA", AnioDesde = 2019, AnioHasta = null, EsCalculado = false, EsEditableAnalista = false,
                CondicionVigencia = "Informativo desde 2019", FuenteOficial = FuenteF101Oficial,
                PatronesTexto = new[] { @"Anticipo\s+calculado\s+pr[óo]ximo\s+a[ñn]o" }
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "401", Descripcion = "IR causado Microempresas (ref. Excel; en F101 actual 401 es Activos Biológicos)",
                TipoDato = "MONEDA", AnioDesde = 2020, AnioHasta = 2021, EsCalculado = false, EsEditableAnalista = false,
                PendienteValidacion = true,
                CondicionVigencia = "Pendiente de validación: no coincide con casillero 401 de F101 vigente",
                FuenteOficial = "Pendiente validación contra Formulario 125 SRI"
            },
            new CasilleroRentaDefinicion
            {
                TipoContribuyente = TipoContribuyenteRenta.Sociedad, TipoFormulario = "101",
                Casillero = "402", Descripcion = "Retenciones Microempresas (ref. Excel; en F101 actual 402 es Activos Biológicos)",
                TipoDato = "MONEDA", AnioDesde = 2020, AnioHasta = 2021, EsCalculado = false, EsEditableAnalista = false,
                PendienteValidacion = true,
                CondicionVigencia = "Pendiente de validación: no coincide con casillero 402 de F101 vigente",
                FuenteOficial = "Pendiente validación contra Formulario 125 SRI"
            }
        };

        public static IReadOnlyList<CasilleroRentaDefinicion> ObtenerCatalogo(
            TipoContribuyenteRenta tipo, int anioFiscal, bool incluirPendientesValidacion = false)
        {
            if (tipo != TipoContribuyenteRenta.Sociedad)
                return Array.Empty<CasilleroRentaDefinicion>();

            return CatalogoSociedadesF101
                .Where(c => (incluirPendientesValidacion || !c.PendienteValidacion)
                            && (c.EsVigenteEn(anioFiscal) || !c.PendienteValidacion && c.EsEditableAnalista))
                .ToList();
        }

        public static IReadOnlyList<CasilleroRentaDefinicion> ObtenerCatalogoSociedadesVigenteEn(int anioFiscal)
        {
            return CatalogoSociedadesF101
                .Where(c => !c.PendienteValidacion && c.EsVigenteEn(anioFiscal))
                .ToList();
        }

        public static IReadOnlyList<CasilleroRentaDefinicion> ObtenerCatalogoSociedadesMatriz()
        {
            return CatalogoSociedadesF101.Where(c => !c.PendienteValidacion).ToList();
        }

        public static IReadOnlyList<CasilleroRentaDefinicion> ObtenerCasillerosPendientesValidacion()
        {
            return CatalogoSociedadesF101.Where(c => c.PendienteValidacion).ToList();
        }
    }
}
