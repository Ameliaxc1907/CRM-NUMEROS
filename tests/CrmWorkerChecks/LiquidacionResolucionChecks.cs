using System.Reflection;
using ApiTramites.Services;

internal static class LiquidacionResolucionChecks
{
    public static void Run()
    {
        const string tramite = "1170120251098382";
        const string numero = "117012025RDEV1002801";
        var fecha = new DateTime(2025, 11, 19);
        var type = typeof(SriService).Assembly.GetType("ApiTramites.CrmWorker.LiquidacionResolucionPdf", true)!;
        var leer = type.GetMethod("Leer", BindingFlags.Public | BindingFlags.Static)!;
        var texto = type.GetMethod("LeerTexto", BindingFlags.NonPublic | BindingFlags.Static)!;
        var checks = 0;
        void Check(bool ok, string nombre)
        {
            if (!ok) throw new Exception(nombre);
            checks++;
            Console.WriteLine("OK: " + nombre);
        }
        ResultadoValorConIntereses? Texto(string contenido, string titular = tramite) =>
            (ResultadoValorConIntereses?)texto.Invoke(null, new object[]
            {
                "Resolución. TRÁMITE No. " + titular + ". RESUELVE: " + contenido, tramite, numero, fecha
            });
        ResultadoValorConIntereses? Pdf(string ruta, string titular, string resolucion)
        {
            if (!File.Exists(ruta)) throw new FileNotFoundException("Falta el PDF de prueba.", ruta);
            return (ResultadoValorConIntereses?)leer.Invoke(null, new object[] { ruta, titular, resolucion, fecha });
        }
        void Importes(ResultadoValorConIntereses? resultado, decimal total, decimal deuda, decimal neto, string nombre)
        {
            Check(resultado?.TieneImportesCompletos == true && resultado.Emision!.Valor == total
                && resultado.ValorDeudaCompensada == deuda && resultado.ValorDevolucionCompensada == neto, nombre);
        }

        var banco = Pdf("AspxMvc/Documentos/SeguimientoTramites/1170120251098382/GALARZA LOZA OSWALDO EFRAIN/117012025RDEV1002801.pdf", tramite, numero);
        Importes(banco, 515.23m, 0m, 515.23m, "PDF real IVA: suma mensual y totales, incluida compensación cero");
        Check(banco!.Emision!.FormaPago == "BANCO" && banco.Emision.Fuente == "RESOLUCION_DEVOLUCION",
            "Modalidad bancaria reconocida sin confundir resolución con acreditación efectiva");
        Check(!System.Text.Json.JsonSerializer.Serialize(banco).Contains("TieneImportesCompletos", StringComparison.Ordinal),
            "Conserva el contrato de serialización del resultado");
        Check(Pdf("AspxMvc/Documentos/SeguimientoTramites/1170120251098382/GALARZA LOZA OSWALDO EFRAIN/117012025RDEV1002801.pdf", "1170120251098383", numero) is null,
            "Rechaza un PDF de otro trámite");

        var glasfeld = Pdf("AspxMvc/Documentos/SeguimientoTramites/1040120250041751/GLASFELD RODRIGUEZ JORGE HERMANN/104012025RDEV0045132.pdf",
            "1040120250041751", "104012025RDEV0045132");
        Importes(glasfeld, 159.09m, 0m, 159.09m, "PDF real Glasfeld: meses en varias líneas no interrumpen la tabla de liquidación");
        Check(glasfeld!.Emision!.FormaPago == "BANCO", "Glasfeld: reconoce acreditación en cuenta sin inventar fecha efectiva");

        var compensacion = Pdf("AspxMvc/Documentos/SeguimientoTramites/1170120260865393/compensacion/DE LA TORRE TERAN MARTHA MARIA GENOVEVA/DZ9-COZRCMC26-00002992.pdf",
            "1170120260865393", "DZ9-COZRCMC26-00002992");
        Importes(compensacion, 1287.65m, 74.58m, 1213.07m, "PDF real de compensación conserva sus tres importes");
        Check(!string.IsNullOrEmpty(compensacion!.RutaPdfCompensacion), "Conserva el respaldo específico de compensación");

        Check(Pdf("AspxMvc/Documentos/SeguimientoTramites/1170120260872254/resolucion-renta/117012026RDEV0786182.pdf",
            "1170120260872254", "117012026RDEV0786182") is null,
            "PDF real Molina: capital e intereses por calcular no equivalen a liquidación ni compensación cero");
        Check(Pdf("AspxMvc/Documentos/SeguimientoTramites/1170120260497826/AZURIANECUADOR S.A.S/117012026RDEV0885176.pdf",
            "1170120260497826", "117012026RDEV0885176") is null,
            "PDF real Azurianecuador: ordenar verificar deudas y emitir una nota no confirma compensación cero");

        Importes(Texto("Capital aprobado: 100.00 Intereses reconocidos: 5.25 Compensación SRI: 0 Neto devuelto: 105.25 Mediante transferencia bancaria."),
            105.25m, 0, 105.25m, "Intereses explícitos y compensación cero");
        Importes(Texto("Capital: 1.000,00 Intereses: 50,25 Compensación: 50,25 Neto a devolver: 1.000,00."),
            1050.25m, 50.25m, 1000m, "Formato monetario español y suma de capital e intereses");
        Importes(Texto("Total antes de compensación: 100.00 Compensación: 100.00 Neto: 0.00 Mediante nota de crédito."),
            100m, 100m, 0m, "Compensación total con neto cero");
        Importes(Texto("Total con intereses: 0.00 Compensación: 0.00 Neto: 0.00."),
            0m, 0m, 0m, "Resolución con importes explícitos en cero");
        Importes(Texto("Total con intereses: 75.00 Sin compensación."),
            75m, 0m, 75m, "Sin compensación expresamente indicado permite obtener el neto");
        Check(Texto("Total con intereses: 100.00 Neto: 100.00.") is null, "No inventa compensación cero por ausencia del dato");
        Check(Texto("Capital: 100.00 Compensación: 0.00.") is null, "No inventa intereses ni total a partir del capital aislado");
        Check(Texto("Total con intereses: 105.00 Compensación: 10.00 Neto: 100.00.") is null, "Rechaza importes que no cuadran");
        Check(Texto("Total con intereses: 100.00 Compensación: -1.00 Neto: 101.00.") is null, "Rechaza compensación negativa");
        Check(Texto("Total con intereses: 100.00 Total con intereses: 110.00 Compensación: 0.00 Neto: 100.00.") is null,
            "Rechaza totales contradictorios");

        var emision = new ResultadoValorConIntereses(new EmisionSri("MOV-1", fecha.AddDays(10), 515.23m, "BUZON", "BANCO"), "Emisión verificada.");
        var combinado = SriValorConIntereses.CompletarConRespaldo(emision, banco);
        Importes(combinado, 515.23m, 0m, 515.23m, "Combina fuentes coincidentes sin perder la emisión real");
        Check(combinado.Emision == emision.Emision, "Conserva fecha y código de la emisión verificada");
        var distinta = SriValorConIntereses.CompletarConRespaldo(emision with { Emision = emision.Emision! with { Valor = 520m } }, banco);
        Check(!distinta.TieneImportesCompletos && distinta.Emision!.Valor == 520m && !distinta.ValorDeudaCompensada.HasValue,
            "No mezcla el total de una emisión diferente con el neto de la resolución");
        Check(SriValorConIntereses.CompletarConRespaldo(emision, null) == emision,
            "Conserva resultados parciales sin convertir datos desconocidos en cero");
        var sinCompensacion = SriValorConIntereses.CompletarConRespaldo(emision, new(null, "El SRI no mostró una resolución de compensación del trámite."));
        Check(sinCompensacion.Emision == emision.Emision && !sinCompensacion.TieneImportesCompletos
            && sinCompensacion.Mensaje.Contains("El SRI no mostró", StringComparison.Ordinal),
            "Conserva el total y explica por qué compensación y neto siguen pendientes");
        Check(SriValorConIntereses.CompletarConRespaldo(banco, new(null, "Consulta de respaldo incompleta.")) == banco,
            "Un respaldo incompleto no invalida una liquidación comprobada");
        Importes(SriValorConIntereses.CompletarConRespaldo(new(null, "Consulta sin resultado."), banco),
            515.23m, 0m, 515.23m, "La resolución completa respalda una consulta sin emisión");
        Check(SriResolucionCompensacion.LeerTexto("Resolución de Compensación Número de trámite: 1170120251098382 TOTAL DEUDA CONTRIBUYENTE: 0 TOTAL VALORES POR DEVOLVER USD515.23", tramite)?.ValorDeuda == 0,
            "Resolución de compensación admite deuda explícita cero");
        Console.WriteLine($"Liquidación de resoluciones: {checks} comprobaciones correctas.");
    }
}
