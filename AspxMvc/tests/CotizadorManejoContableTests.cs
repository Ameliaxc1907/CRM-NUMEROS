using System;
using System.Collections.Generic;
using System.Linq;
using AspxMvc.Clases;

class CotizadorManejoContableTests
{
    static int Main()
    {
        var parametros = CotizadorManejoContableRepository.ParametrosRespaldoExcel();
        var operaciones = CotizadorManejoContableRepository.OperacionesRespaldoExcel();
        var servicios = CotizadorManejoContableRepository.ServiciosAdicionalesRespaldoExcel();

        int passed = 0;

        // 1. Dependencias automáticas exactas (55 ventas -> 55 cobros, 65 compras -> 65 pagos)
        var solDeps = new CotizacionMcSolicitudDto
        {
            Modalidad = ModalidadesManejoContable.Integral,
            TipoEmpresa = "BIENES",
            EsAgenteRetencion = false,
            Operaciones = new List<OperacionCantidadInputDto>
            {
                new OperacionCantidadInputDto { CodigoOperacion = "INT_VTA_EMISION_FACT", CantidadMensual = 55 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_VTA_REGISTRO_COBROS", CantidadMensual = 0 }, // Debe ignorarse y tomar 55
                new OperacionCantidadInputDto { CodigoOperacion = "INT_COM_INGRESO_FACT", CantidadMensual = 65 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_COM_REGISTRO_PAGOS", CantidadMensual = 10 }  // Debe ignorarse y tomar 65
            }
        };
        var resDeps = CotizadorManejoContableEngine.Calcular(solDeps, parametros, operaciones, servicios);
        AssertEqual(55, resDeps.Operaciones.First(o => o.CodigoOperacion == "INT_VTA_REGISTRO_COBROS").CantidadMensual, "55 ventas -> 55 cobros");
        AssertEqual(65, resDeps.Operaciones.First(o => o.CodigoOperacion == "INT_COM_REGISTRO_PAGOS").CantidadMensual, "65 compras -> 65 pagos");
        // Minutos: 55*3 + 55*2 + 65*3 + 65*5 = 165 + 110 + 195 + 325 = 795 min = 13.25 h
        AssertEqual(795m, resDeps.TotalMinutos, "Minutos con dependencias automáticas");
        AssertEqual(13.25m, resDeps.TotalHoras, "Horas con dependencias automáticas");
        passed++;

        // 2. Caso exacto del Excel (LLENAR + COTIZADOR MANEJO: Integral, Bienes, No Agente, 27.00 horas)
        var solExcel = new CotizacionMcSolicitudDto
        {
            Modalidad = ModalidadesManejoContable.Integral,
            TipoEmpresa = "BIENES",
            EsAgenteRetencion = false,
            Operaciones = new List<OperacionCantidadInputDto>
            {
                new OperacionCantidadInputDto { CodigoOperacion = "INT_VTA_EMISION_FACT", CantidadMensual = 70 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_COM_INGRESO_FACT", CantidadMensual = 65 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CONC_BANCARIA", CantidadMensual = 3 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CONC_TARJETAS", CantidadMensual = 2 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_PROCESO_NOMINA", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_TRI_DECLARACIONES", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_GES_REUNION_MENSUAL", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_ELAB_BALANCES", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_ORDENES_PAGO", CantidadMensual = 30 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CAJA_CHICA", CantidadMensual = 4 }
            }
        };
        var resExcel = CotizadorManejoContableEngine.Calcular(solExcel, parametros, operaciones, servicios);
        AssertEqual(1620.00m, resExcel.TotalMinutos, "Excel TotalMinutos (auto cobros=70 y auto pagos=65)");
        AssertEqual(27.00m, resExcel.TotalHoras, "Excel TotalHoras");
        AssertEqual(375.53m, resExcel.CostoOperativo, "Excel CostoOperativo");
        AssertEqual(75.11m, resExcel.RecargoBienes, "Excel RecargoBienes");
        AssertEqual(643.77m, resExcel.HonorarioMensualSugerido, "Excel HonorarioMensualSugerido");
        AssertEqual(193.13m, resExcel.GananciaEstimada, "Excel GananciaEstimada");
        AssertEqual(0.3000m, resExcel.MargenReal, "Excel MargenReal");
        AssertEqual(23.84m, resExcel.TarifaImplicitaHora, "Excel TarifaImplicitaHora");
        passed++;

        // 3. Supervisión + dependencia LLENAR!C16=C11 (revisión compras -> revisión retenciones) + 10 actividades comunes
        var solSup = new CotizacionMcSolicitudDto
        {
            Modalidad = ModalidadesManejoContable.Supervision,
            TipoEmpresa = "SERVICIOS",
            EsAgenteRetencion = true,
            Operaciones = new List<OperacionCantidadInputDto>
            {
                new OperacionCantidadInputDto { CodigoOperacion = "SUP_VTA_REVISION_FACT", CantidadMensual = 90 },
                new OperacionCantidadInputDto { CodigoOperacion = "SUP_COM_REVISION_FACT", CantidadMensual = 60 },
                new OperacionCantidadInputDto { CodigoOperacion = "SUP_CTL_LIQ_VIAJES", CantidadMensual = 1 }
            }
        };
        var resSup = CotizadorManejoContableEngine.Calcular(solSup, parametros, operaciones, servicios);
        AssertEqual(60, resSup.Operaciones.First(o => o.CodigoOperacion == "SUP_RET_REVISION").CantidadMensual, "Revisión compras=60 -> Revisión retenciones=60");
        // 90*2 + 60*2 + 60*2 + 1*60 = 180+120+120+60 = 480 min = 8.00 h
        AssertEqual(8.00m, resSup.TotalHoras, "Supervisión TotalHoras con actividad común");
        AssertTrue(resSup.RecargoBienes == 0m && resSup.RecargoRetencion > 0m, "Servicios + Agente Retención 10%");
        passed++;

        // 4. Cantidades cero y elevadas
        var resCero = CotizadorManejoContableEngine.Calcular(new CotizacionMcSolicitudDto { Modalidad = "INTEGRAL", TipoEmpresa = "SERVICIOS" }, parametros, operaciones, servicios);
        AssertEqual(0m, resCero.HonorarioMensualSugerido, "Cero operaciones -> $0.00");

        var solAlta = new CotizacionMcSolicitudDto
        {
            Modalidad = "INTEGRAL",
            TipoEmpresa = "BIENES",
            EsAgenteRetencion = true,
            Operaciones = new List<OperacionCantidadInputDto> { new OperacionCantidadInputDto { CodigoOperacion = "INT_VTA_EMISION_FACT", CantidadMensual = 5000 } }
        };
        var resAlta = CotizadorManejoContableEngine.Calcular(solAlta, parametros, operaciones, servicios);
        // 5000*3 + 5000*2 = 25000 min = 416.67 h
        AssertEqual(416.67m, resAlta.TotalHoras, "Cantidades elevadas incluyen cobros automáticos");
        passed++;

        // 5. Independencia total: Otros Servicios Contables NO alteran Manejo Contable
        var solConAdic = new CotizacionMcSolicitudDto
        {
            Modalidad = "INTEGRAL",
            TipoEmpresa = "BIENES",
            Operaciones = solExcel.Operaciones,
            ServiciosAdicionales = new List<ServicioAdicionalInputDto>
            {
                new ServicioAdicionalInputDto { CodigoServicio = "SRV_ATS", Seleccionado = true, ParametroEntrada = "130", Cantidad = 1 },
                new ServicioAdicionalInputDto { CodigoServicio = "SRV_REBEFICS", Seleccionado = true, ParametroEntrada = "16-20", Cantidad = 1 }
            }
        };
        var resIndep = CotizadorManejoContableEngine.Calcular(solConAdic, parametros, operaciones, servicios);
        AssertEqual(643.77m, resIndep.HonorarioMensualSugerido, "Honorario Manejo Contable no cambia");
        AssertEqual(643.77m, resIndep.TotalMensualConAdicionales, "TotalMensual == Honorario (sin sumar adicionales)");
        AssertEqual(0m, resIndep.TotalServiciosMensuales, "TotalServiciosMensuales == 0");
        AssertEqual(0m, resIndep.TotalServiciosAnuales, "TotalServiciosAnuales == 0");
        AssertEqual(0m, resIndep.TotalServiciosPuntuales, "TotalServiciosPuntuales == 0");
        AssertEqual(0, resIndep.ServiciosAdicionales.Count, "Lista de servicios en cotización MC vacía");

        // Calculadora independiente: ATS, Retenciones, REBEFICS, ADI, Municipio, Cierre
        var calcAts = CotizadorManejoContableEngine.CalcularOtrosServiciosIndependiente(new List<ServicioAdicionalInputDto>
        {
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_ATS", Seleccionado = true, ParametroEntrada = "130", Cantidad = 1 },
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_RET_FUENTE", Seleccionado = true, ParametroEntrada = "9", Cantidad = 1 },
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_REBEFICS", Seleccionado = true, ParametroEntrada = "16-20", Cantidad = 1 },
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_ADI_DIVIDENDOS", Seleccionado = true, ParametroEntrada = "1-5", Cantidad = 1 },
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_MUNICIPIO_QUITO", Seleccionado = true, Cantidad = 2 },
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_CIERRE_ANIO", Seleccionado = true, ParametroEntrada = "MOVIMIENTO_MAYOR_200", Cantidad = 1 }
        }, servicios, 350m);
        AssertEqual(116.00m, calcAts.First(x => x.CodigoServicio == "SRV_ATS").ValorTotal, "ATS 130 = $116");
        AssertEqual(20.00m, calcAts.First(x => x.CodigoServicio == "SRV_RET_FUENTE").ValorTotal, "Ret 9 = $20");
        AssertEqual(320.00m, calcAts.First(x => x.CodigoServicio == "SRV_REBEFICS").ValorTotal, "REBEFICS 16-20 = $320");
        AssertEqual(40.00m, calcAts.First(x => x.CodigoServicio == "SRV_ADI_DIVIDENDOS").ValorTotal, "ADI 1-5 = $40");
        AssertEqual(100.00m, calcAts.First(x => x.CodigoServicio == "SRV_MUNICIPIO_QUITO").ValorTotal, "Municipio 2 años = $100");
        AssertEqual(350.00m, calcAts.First(x => x.CodigoServicio == "SRV_CIERRE_ANIO").ValorTotal, "Cierre >$200 ref $350 = $350");

        var casosRetencion = new[]
        {
            new[] { 0m, 20.00m }, new[] { 5m, 20.00m }, new[] { 9m, 20.00m },
            new[] { 10m, 20.00m }, new[] { 11m, 20.00m }, new[] { 20m, 20.00m },
            new[] { 39m, 20.00m }, new[] { 40m, 20.00m }, new[] { 41m, 20.50m },
            new[] { 50m, 25.00m }, new[] { 100m, 50.00m }
        };
        foreach (var caso in casosRetencion)
        {
            var rRet = CotizadorManejoContableEngine.CalcularOtrosServiciosIndependiente(new List<ServicioAdicionalInputDto>
            {
                new ServicioAdicionalInputDto { CodigoServicio = "SRV_RET_FUENTE", Seleccionado = true, ParametroEntrada = ((int)caso[0]).ToString(), Cantidad = 1 }
            }, servicios);
            AssertEqual(caso[1], rRet.First(x => x.CodigoServicio == "SRV_RET_FUENTE").ValorTotal, "Retención mov=" + caso[0]);
        }
        var calcAts11 = CotizadorManejoContableEngine.CalcularOtrosServiciosIndependiente(new List<ServicioAdicionalInputDto>
        {
            new ServicioAdicionalInputDto { CodigoServicio = "SRV_ATS", Seleccionado = true, ParametroEntrada = "11", Cantidad = 1 }
        }, servicios);
        AssertEqual(20.80m, calcAts11.First(x => x.CodigoServicio == "SRV_ATS").ValorTotal, "ATS 11 = $20.80");
        passed++;

        // 6. Margen < 30% y permisos
        var solMargen = new CotizacionMcSolicitudDto
        {
            Modalidad = "INTEGRAL",
            TipoEmpresa = "SERVICIOS",
            MargenPersonalizado = 0.20m,
            Operaciones = new List<OperacionCantidadInputDto> { new OperacionCantidadInputDto { CodigoOperacion = "INT_VTA_EMISION_FACT", CantidadMensual = 60 } }
        };
        var resMargen = CotizadorManejoContableEngine.Calcular(solMargen, parametros, operaciones, servicios);
        AssertTrue(resMargen.DiagnosticoPrecio.Contains("MARGEN BAJO"), "Diagnóstico margen < 30%");

        var permAsesor = CotizadorManejoContableService.ObtenerPermisos(3);
        AssertTrue(permAsesor.PuedeCrear && !permAsesor.PuedeVerDesgloseInterno && !permAsesor.PuedeModificarMargenes, "Permisos Asesor Comercial");
        passed++;

        // 7. Verificar exactamente las 13 categorías y 20 descripciones oficiales del Excel
        var categoriasEsperadas = new[]
        {
            "VENTAS", "COMPRAS", "RETENCIONES", "CONCILIACIÓN BANCARIA",
            "CONCILIACIÓN BANCARIA TARJETA", "NÓMINA", "DECLARACIONES TRIBUTARIAS",
            "REUNION MENSUAL", "GENERACION DE BALANCES", "LIQUIDACION DE VIAJES",
            "PAGOS Cash Management Produbanco", "ACTIVOS FIJOS", "CAJA CHICA"
        };
        var catsPresentes = operaciones.Select(o => o.Categoria).Distinct().ToList();
        AssertEqual(13, catsPresentes.Count, "13 categorías oficiales");
        foreach (var c in categoriasEsperadas)
            AssertTrue(catsPresentes.Contains(c), "Categoría presente: " + c);

        var nombresEsperados = new[]
        {
            "Emisión de facturas de venta", "Revisión de Facturas de venta", "Registro de cobros de clientes",
            "Ingreso de facturas de compra", "Revisión de facturas de compra", "Registro de pagos",
            "Elaboración Liquidación de compras exterior", "Ingreso de retenciones", "Emisión de retenciones",
            "Revisión de las retenciones", "Conciliación de movimiento bancario", "Conciliación tarjeta de crédito",
            "Proceso de nómina por empleado", "Elaboración de declaración tributaria", "Reunión mensual",
            "Elaboracion de balances", "Ingreso de comprobantes", "Ingreso de ordenes de pago",
            "Control de la depreciación", "Registro contable caja Chica"
        };
        var nombresPresentes = operaciones.Select(o => o.Nombre).Distinct().ToList();
        AssertEqual(20, nombresPresentes.Count, "20 operaciones oficiales");
        foreach (var n in nombresEsperados)
            AssertTrue(nombresPresentes.Contains(n), "Operación presente: " + n);
        passed++;

        // 8. Prueba A: Cotización sin operaciones (0.00 h) no mezcla adicionales
        var solSoloAdic = new CotizacionMcSolicitudDto
        {
            Modalidad = ModalidadesManejoContable.Supervision,
            TipoEmpresa = "SERVICIOS",
            ServiciosAdicionales = new List<ServicioAdicionalInputDto>
            {
                new ServicioAdicionalInputDto { CodigoServicio = "SRV_ATS", Seleccionado = true, ParametroEntrada = "180", Cantidad = 1 }
            }
        };
        var resSoloAdic = CotizadorManejoContableEngine.Calcular(solSoloAdic, parametros, operaciones, servicios);
        AssertEqual(0m, resSoloAdic.TotalHoras, "Sin operaciones: 0.00 horas");
        AssertEqual(0m, resSoloAdic.CostoOperativo, "Sin operaciones: $0.00 operativo");
        AssertEqual(0m, resSoloAdic.HonorarioMensualSugerido, "Sin operaciones: $0.00 honorario");
        AssertEqual(13, resSoloAdic.Categorias.Count, "Siempre devuelve las 13 categorías");
        AssertTrue(resSoloAdic.DiagnosticoPrecio == "SIN OPERACIONES COTIZADAS", "Diagnóstico sin operaciones");
        passed++;

        // 9. Prueba B: Escenario equivalente Excel 25.75h / 25.82h (55 ventas, 65 compras, bancos, etc.)
        var sol25 = new CotizacionMcSolicitudDto
        {
            Modalidad = ModalidadesManejoContable.Integral,
            TipoEmpresa = "BIENES",
            EsAgenteRetencion = false,
            NumeroSucursales = 1,
            Operaciones = new List<OperacionCantidadInputDto>
            {
                new OperacionCantidadInputDto { CodigoOperacion = "INT_VTA_EMISION_FACT", CantidadMensual = 55 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_COM_INGRESO_FACT", CantidadMensual = 65 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CONC_BANCARIA", CantidadMensual = 3 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CONC_TARJETAS", CantidadMensual = 2 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_PROCESO_NOMINA", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_TRI_DECLARACIONES", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_GES_REUNION_MENSUAL", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_ELAB_BALANCES", CantidadMensual = 1 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_ORDENES_PAGO", CantidadMensual = 30 },
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CAJA_CHICA", CantidadMensual = 4 }
            }
        };
        var res25 = CotizadorManejoContableEngine.Calcular(sol25, parametros, operaciones, servicios);
        AssertEqual(25.75m, res25.TotalHoras, "25.75 horas (1545 min)");
        AssertEqual(358.14m, res25.CostoOperativo, "Costo operativo $358.14");
        AssertEqual(71.63m, res25.RecargoBienes, "Recargo Bienes $71.63");
        AssertEqual(613.96m, res25.HonorarioMensualSugerido, "Honorario $613.96");
        AssertEqual(13, res25.Categorias.Count, "13 categorías en resumen");
        AssertEqual(100.0m, res25.Categorias.Sum(c => c.PorcentajeTiempo), "Suma de porcentajes = 100%");
        passed++;

        // 10. Escenario 7.07h (424 min = $98.29): Servicios ($140.41) vs Bienes (+$19.66 = $168.50)
        var sol707Serv = new CotizacionMcSolicitudDto
        {
            Modalidad = ModalidadesManejoContable.Integral,
            TipoEmpresa = "SERVICIOS",
            EsAgenteRetencion = false,
            Operaciones = new List<OperacionCantidadInputDto>
            {
                new OperacionCantidadInputDto { CodigoOperacion = "INT_CTL_CONC_BANCARIA", CantidadMensual = 7 }, // 420 min
                new OperacionCantidadInputDto { CodigoOperacion = "INT_RET_EMISION", CantidadMensual = 1 }       // 4 min -> 424 min = 7.07 h
            }
        };
        var res707Serv = CotizadorManejoContableEngine.Calcular(sol707Serv, parametros, operaciones, servicios);
        AssertEqual(7.07m, res707Serv.TotalHoras, "7.07 horas");
        AssertEqual(98.29m, res707Serv.CostoOperativo, "$98.29 costo operativo");
        AssertEqual(0.00m, res707Serv.RecargoBienes, "Servicios: $0.00 recargo");
        AssertEqual(140.41m, res707Serv.HonorarioMensualSugerido, "Servicios: $140.41 honorario");

        sol707Serv.TipoEmpresa = "BIENES";
        var res707Bienes = CotizadorManejoContableEngine.Calcular(sol707Serv, parametros, operaciones, servicios);
        AssertEqual(19.66m, res707Bienes.RecargoBienes, "Bienes: $19.66 recargo (20% de $98.29)");
        AssertEqual(168.50m, res707Bienes.HonorarioMensualSugerido, "Bienes: $168.50 honorario");
        passed++;

        // 11. Generación de PDF comercial (completo, pocos servicios, observaciones extensas + sin datos internos)
        solExcel.NombreCliente = "EMPRESA DEMO S.A.";
        solExcel.Ruc = "1790012345001";
        solExcel.PeriodoCotizacion = "Diciembre 2026";
        solExcel.Observaciones = string.Join(" ", Enumerable.Repeat("Alcance comercial detallado para manejo contable integral con entrega mensual de estados financieros.", 18));

        string logoPath = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "..\\imagenes\\numeros-logo.png");
        byte[] pdfFull = CotizadorManejoContablePdfService.GenerarPdf(solExcel, resExcel, "MC-2026-0001", DateTime.Now, "NÚMEROS", logoPath);
        AssertTrue(pdfFull.Length > 1000, "PDF generado con tamaño válido");
        string pdfTextAscii = System.Text.Encoding.GetEncoding(1252).GetString(pdfFull);
        AssertTrue(pdfTextAscii.StartsWith("%PDF-1.4"), "Encabezado %PDF-1.4 válido");
        AssertTrue(pdfTextAscii.Contains("%%EOF"), "Trailer %%EOF válido");
        AssertTrue(pdfTextAscii.Contains("643.77"), "PDF contiene Honorario mensual sugerido");
        AssertTrue(!pdfTextAscii.Contains("375.53") && !pdfTextAscii.Contains("193.13"), "PDF NO expone costos internos ni ganancia");

        string nombreArch = CotizadorManejoContablePdfService.ConstruirNombreArchivo("EMPRESA DEMO / S.A.", "MC-2026-0001");
        AssertEqual("Cotizacion_ManejoContable_EMPRESA_DEMO_SA_MC_2026_0001.pdf", nombreArch, "Nombre de archivo sanitizado");

        byte[] pdfMin = CotizadorManejoContablePdfService.GenerarPdf(sol707Serv, res707Bienes, "BORRADOR", DateTime.Now, "NÚMEROS", logoPath);
        AssertTrue(pdfMin.Length > 800, "PDF con pocos servicios generado correctamente");
        passed++;

        // 12. Validación de clave de idempotencia para prevención de duplicados
        solExcel.ClaveIdempotencia = "mc-test-1234-ABCD_5678!@#";
        string claveNorm = CotizadorManejoContableRepository.NormalizarClaveIdempotencia(solExcel.ClaveIdempotencia);
        AssertEqual("mc-test-1234-ABCD_5678", claveNorm, "NormalizarClaveIdempotencia sanitiza correctamente");
        AssertEqual("", CotizadorManejoContableRepository.NormalizarClaveIdempotencia("   "), "NormalizarClaveIdempotencia vacía");
        passed++;

        Console.WriteLine("TODAS LAS PRUEBAS PASARON: " + passed + "/12 bloques verificados.");
        return 0;
    }

    static void AssertEqual(string expected, string actual, string label)
    {
        if (!string.Equals(expected, actual, StringComparison.Ordinal))
            throw new Exception(label + " -> esperado: " + expected + ", actual: " + actual);
    }

    static void AssertEqual(decimal expected, decimal actual, string label)
    {
        if (Math.Abs(expected - actual) > 0.01m)
            throw new Exception(label + " -> esperado: " + expected + ", actual: " + actual);
    }

    static void AssertTrue(bool cond, string label)
    {
        if (!cond)
            throw new Exception("Falló aserción: " + label);
    }
}
