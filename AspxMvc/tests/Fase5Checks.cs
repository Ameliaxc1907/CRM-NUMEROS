using System;
using System.Collections.Generic;
using System.CodeDom.Compiler;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;
using AspxMvc.GestionTributaria;
using Microsoft.CSharp;

internal static class Fase5Checks
{
    private static int funcionales;
    private static int estaticas;

    public static int Main(string[] args)
    {
        if (args.Length != 1) { Console.Error.WriteLine("Indique la carpeta AspxMvc."); return 1; }
        string root = Path.GetFullPath(args[0]);
        AppDomain.CurrentDomain.AssemblyResolve += delegate(object sender, ResolveEventArgs e)
        {
            string path = Path.Combine(root, "bin", new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(path) ? Assembly.LoadFrom(path) : null;
        };
        try
        {
            Run(root);
            Console.WriteLine("RESULTADO: {0} funcionales en memoria y {1} estaticas OK. Sin BD, worker ni servicios externos.", funcionales, estaticas);
            return 0;
        }
        catch (Exception ex) { Console.Error.WriteLine(ex); return 1; }
    }

    private static void Check(bool condition, string name, bool sourceOnly = false)
    {
        if (!condition) throw new Exception("FALLO: " + name);
        if (sourceOnly) estaticas++; else funcionales++;
        Console.WriteLine("OK [{0}] {1}", sourceOnly ? "ESTATICA" : "MEMORIA", name);
    }

    private static void Reject(Action action, string name)
    {
        try { action(); }
        catch (InvalidOperationException) { Check(true, name); return; }
        throw new Exception("No se rechazo: " + name);
    }

    private static void Run(string root)
    {
        ResolucionDefinitivaService.ValidarRegistroResolucion(false, false);
        Check(true, "Registro permitido antes de validar y sin liquidacion");
        Reject(delegate { ResolucionDefinitivaService.ValidarRegistroResolucion(true, false); }, "No regrabar resolucion validada");
        Reject(delegate { ResolucionDefinitivaService.ValidarRegistroResolucion(false, true); }, "No modificar resolucion con liquidacion");
        Reject(delegate { ResolucionDefinitivaService.ValidarRegistroResolucion(true, true); }, "Validacion y liquidacion existentes");
        var financiera = new ResolucionDefinitivaService.ResolucionFinanciera {
            Id=1, TramiteId=2, OrdenId=3, VentaId=4, NumeroResolucion="RES-1", FechaResolucion=new DateTime(2026,1,1),
            Capital=100m, TotalConIntereses=110m, CompensacionSri=5m, NetoSri=105m, FormaPago="BANCO", NumeroNotaCredito="" };
        ResolucionDefinitivaService.ValidarCoincidenciaFinanciera(financiera, financiera);
        Check(true, "Datos operativos coincidentes con la instantanea");
        foreach (string propiedad in new[] { "TramiteId", "OrdenId", "VentaId", "NumeroResolucion", "FechaResolucion", "Capital", "TotalConIntereses", "CompensacionSri", "NetoSri", "FormaPago", "NumeroNotaCredito" })
        {
            var copia = new ResolucionDefinitivaService.ResolucionFinanciera();
            foreach (PropertyInfo p in financiera.GetType().GetProperties()) p.SetValue(copia,p.GetValue(financiera,null),null);
            PropertyInfo cambio = financiera.GetType().GetProperty(propiedad);
            object valor = cambio.PropertyType == typeof(int) ? (object)99 : cambio.PropertyType == typeof(decimal) ? (object)99m
                : cambio.PropertyType == typeof(DateTime) ? (object)new DateTime(2026,1,2) : "OTRO";
            cambio.SetValue(copia,valor,null);
            Reject(delegate { ResolucionDefinitivaService.ValidarCoincidenciaFinanciera(financiera,copia); }, "Bloquear diferencia operativa: "+propiedad);
        }
        Reject(delegate { ResolucionDefinitivaService.ValidarCoincidenciaFinanciera(financiera,null); }, "No completar instantanea faltante");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(-1m, 10m, 0m, 10m); }, "Capital negativo");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(10m, 9m, 0m, 9m); }, "Total inferior a capital");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(10m, 12m, -1m, 12m); }, "Compensacion negativa");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(10m, 12m, 13m, 0m); }, "Compensacion superior al total");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(10m, 12m, 0m, -1m); }, "Neto negativo");
        Check(ResolucionDefinitivaService.ValidarMontosResolucion(2345.67m, 2890.89m, 300m, 2590.89m) == 545.22m, "Interes = total menos capital, con decimales exactos");
        Check(ResolucionDefinitivaService.ValidarMontosResolucion(0m, 0m, 0m, 0m) == 0m, "Una resolucion expresa de cero sigue siendo registrable");
        Check(ResolucionDefinitivaService.ValidarMontosResolucion(10m, 12m, 12m, 0m) == 2m, "Compensacion total");
        Check(ResolucionDefinitivaService.ValidarMontosResolucion(10m, 12m, 0m, 11m) == 2m, "Se conserva el neto informado por el SRI");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(1.001m, 2m, 0m, 2m); }, "No redondear silenciosamente capital");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(1m, 2.001m, 0m, 2m); }, "Precision de total");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(1m, 2m, 0.001m, 2m); }, "Precision de compensacion");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(1m, 2m, 0m, 2.001m); }, "Precision de neto");
        Reject(delegate { ResolucionDefinitivaService.ValidarMontosResolucion(1m, 10000000000000000m, 0m, 0m); }, "Limite decimal(18,2)");

        CultureInfo original = CultureInfo.CurrentCulture;
        try
        {
            foreach (string culture in new[] { "en-US", "es-EC" })
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo(culture);
                foreach (string text in new[] { "1250,50", "1250.50", " 1250,50 ", "1,250.50", "1.250,50" })
                    Check(ResolucionDefinitivaService.LeerMontoResolucion(text) == 1250.50m, "Importe " + text + " en " + culture);
            }
        }
        finally { System.Threading.Thread.CurrentThread.CurrentCulture = original; }
        foreach (string text in new[] { "7,480.37", "7.480,37", "7480.37", "7480,37" })
            Check(ResolucionDefinitivaService.LeerMontoResolucion(text) == 7480.37m, "Importe de Excel sin cambiar miles ni centavos: " + text);
        foreach (string text in new[] { "", "-1", "1.234", "7,48.37", "7,480.371", "1e3", "NaN", "10000000000000000" })
        {
            string invalid = text;
            Reject(delegate { ResolucionDefinitivaService.LeerMontoResolucion(invalid); }, "Importe invalido: " + text);
        }

        Check(ResolucionDefinitivaService.ValidarFormaPago(" banco ", null) == "BANCO", "Banco normalizado");
        foreach (string pago in new[] { "NOTA DE CREDITO", "NOTA_CREDITO", "NOTA CREDITO" })
            Check(ResolucionDefinitivaService.ValidarFormaPago(pago, "NC-123") == "NOTA DE CREDITO", "NCD normalizada: " + pago);
        Check(ResolucionDefinitivaService.ValidarFormaPago("NO APLICA", null) == "NO APLICA", "Modalidad existente NO APLICA");
        Reject(delegate { ResolucionDefinitivaService.ValidarFormaPago("EFECTIVO", null); }, "Modalidad desconocida");
        Reject(delegate { ResolucionDefinitivaService.ValidarFormaPago("NOTA DE CREDITO", ""); }, "NCD sin numero");
        Reject(delegate { ResolucionDefinitivaService.ValidarFormaPago("NOTA DE CREDITO", "NC"); }, "Numero NCD corto");
        Reject(delegate { ResolucionDefinitivaService.ValidarFormaPago("NOTA DE CREDITO", new string('A', 101)); }, "Numero NCD demasiado largo");
        Reject(delegate { Registrar(0, 1); }, "Tramite invalido antes de acceder a BD");
        Reject(delegate { Registrar(1, 0); }, "Usuario invalido antes de acceder a BD");

        // Regresiones documentales de Fases 1-4: solo funciones puras, nunca persistencia.
        Reject(delegate { OrdenesDevolucionesGestionService.ValidarNumeroTramite(""); }, "F4 numero de tramite obligatorio");
        Reject(delegate { OrdenesDevolucionesGestionService.ValidarNumeroTramite("AB"); }, "F4 numero de tramite corto");
        Reject(delegate { OrdenesDevolucionesGestionService.ValidarComprobantePresentacionSri("x.pdf", null); }, "F4 comprobante obligatorio");
        Reject(delegate { DevolucionDocumentalService.ValidarComprobanteSri("x.pdf", Encoding.ASCII.GetBytes("archivo falso")); }, "F4 cabecera PDF");
        byte[] pdfGrande = new byte[5 * 1024 * 1024 + 1];
        Encoding.ASCII.GetBytes("%PDF-").CopyTo(pdfGrande, 0);
        Reject(delegate { DevolucionDocumentalService.ValidarComprobanteSri("x.pdf", pdfGrande); }, "F4 limite de 5 MB");
        Check(DevolucionDocumentalService.TieneAceptacionReclamoRegistrada("VALIDADO") && !DevolucionDocumentalService.TieneAceptacionReclamoRegistrada("FIRMADO"), "F2 aceptacion por carta validada");
        var docs = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>("F701", "VALIDADO") };
        Check(!DevolucionDocumentalService.EvaluarRequisitosAnalisis(docs).EsValido, "F3 carta obligatoria");
        docs.Add(new KeyValuePair<string, string>("CARTA_AUTORIZACION", "VALIDADO"));
        Check(DevolucionDocumentalService.EvaluarRequisitosAnalisis(docs).EsValido, "F3 expediente inicial completo sin comprobante SRI");
        Check(DevolucionDocumentalService.TiposPermitidos.Contains("COMPROBANTE_SRI"), "F4 tipo documental conservado");

        string page = File.ReadAllText(Path.Combine(root, "GestionTributaria", "Seguimiento.aspx"));
        string service = File.ReadAllText(Path.Combine(root, "GestionTributaria", "ResolucionDefinitivaService.cs"));
        string gestion = File.ReadAllText(Path.Combine(root, "GestionTributaria", "OrdenesDevolucionesGestionService.cs"));
        string analisis = File.ReadAllText(Path.Combine(root, "GestionTributaria", "TramitesAnalisis.aspx.cs"));
        string documental = File.ReadAllText(Path.Combine(root, "GestionTributaria", "DevolucionDocumentalService.cs"));
        Check(service.Contains("valorAprobadoIntereses = @totalConIntereses"), "Contrato existente de total con intereses", true);
        Check(service.Contains("resolucionValidada = 1") && service.Contains("formaPagoManual = 1") && service.Contains("estadoCrm = 'CONTESTACION'") && service.Contains("estadoSri = 'CONTESTACION'"), "Estados de resolucion manual", true);
        Check(Regex.IsMatch(service, @"IF @@ROWCOUNT <> 1\s+THROW 51105[^;]+;\s+INSERT INTO dbo.GTResolucionFinancieraValidada")
            && service.IndexOf("INSERT INTO dbo.GTSEGUIMIENTOTRAMITESLOG", service.IndexOf("THROW 51105")) > service.IndexOf("INSERT INTO dbo.GTResolucionFinancieraValidada"), "UPDATE verificado antes de instantanea y bitacora", true);
        Check(!service.Contains("mensaje, fechaCreacion") && service.Contains("RESOLUCION_MANUAL"), "Bitacora compatible con el esquema existente", true);
        Check(service.Contains("VerificarPermisoValidacion(usuario)") && service.Contains("por usuario {10}"), "Permiso existente y usuario en auditoria", true);
        Check(service.Contains("cn.BeginTransaction()") && service.Contains("cn, tx") && service.Contains("tx.Commit()"), "Resolucion y bitacora en la misma transaccion", true);
        Check(service.Contains("orden.Estado IN ('CANCELAR', 'FINALIZADO')") && service.Contains("gestion.Etapa <> 'EN_SEGUIMIENTO'"), "Proteccion de orden cerrada o fuera de seguimiento", true);
        Check(service.Contains("ISNULL(resolucionValidada,0)=0") && page.Contains("ActualizarFormaPagoProvisional"), "La edicion rapida no modifica resoluciones validadas", true);
        Check(Regex.Matches(service, @"ExigirResolucionEditable\(cn, tx, sec\)").Count == 2
            && service.Contains("l.TramiteId=@sec OR l.OrdenId IN"), "Registro completo y modalidad provisional bloqueados con liquidacion existente", true);
        Check(page.Contains("'numeroNotaCredito') IS NOT NULL") && page.Contains("'resolucionValidada') IS NOT NULL") && page.Contains("'fechaResolucionFirme') IS NOT NULL"), "Comprobar estructura de F5 antes de consultar", true);
        Check(page.Contains("lblResIntereses") && page.Contains("Server.HtmlEncode(ex.Message)"), "Desglose de intereses y mensaje codificado", true);
        Match finalizar = Regex.Match(page, @"<asp:LinkButton ID=""btnFinalizarOrden"".*?/>");
        Check(finalizar.Success && finalizar.Value.Contains("CONTESTACION") && finalizar.Value.Contains("ACEPTADA") && finalizar.Value.Contains("PAGADA"), "F4 Finalizar conserva la condicion de liquidacion (corrige la antigua T-5.8)", true);
        Check(gestion.Contains("if (!resolucionValidada)") && gestion.Contains("La liquidación comercial debe estar ACEPTADA o PAGADA."), "Compuerta backend de cierre conservada", true);
        Check(analisis.Contains("activo=1,fechaActualizacion=GETDATE() WHERE idOportunidad=@id"), "F4 reactivacion del seguimiento existente", true);
        Check(analisis.Contains("pnlGestion.Visible = false") && analisis.Contains("tab=aceptadas&venta="), "F4 derivacion del flujo legacy", true);
        Check(gestion.Contains("RestaurarComprobanteSri(ordenId, comprobanteAnterior, comprobanteNuevo)") && documental.Contains("AND RutaArchivo = @rutaNueva"), "F4 compensacion condicionada al comprobante guardado", true);
        VerificarCompuertas(page, finalizar.Value);
        Console.WriteLine("No se invocaron RegistrarResolucionDefinitiva con datos validos, EnviarASeguimiento ni metodos SQL.");
    }

    private static void VerificarCompuertas(string page, string finalizar)
    {
        // Compilar la expresion real de Visible y el metodo real de la pagina; no simular otra regla.
        string expresion = Regex.Match(finalizar, @"Visible='<%# (.*?) %>'").Groups[1].Value;
        string metodo = Regex.Match(page, @"protected bool PuedeLiquidarTramite\(.*?\n    \}", RegexOptions.Singleline).Value;
        Check(expresion.Length > 0 && metodo.Length > 0, "Compuertas reales encontradas en Seguimiento.aspx", true);
        string source = @"using System; using System.Collections.Generic;
public class Compuertas {
    public Dictionary<string, object> Fila = new Dictionary<string, object>();
    private object Eval(string campo) { return Fila[campo]; }
    public bool Finalizar() { return " + expresion + @"; }
    public bool Liquidar(bool validada, string crm, string sri) { return PuedeLiquidarTramite(validada, crm, sri); }
    " + metodo + " }";
        using (var compiler = new CSharpCodeProvider())
        {
            var options = new CompilerParameters { GenerateInMemory = true };
            options.ReferencedAssemblies.Add("System.dll");
            CompilerResults result = compiler.CompileAssemblyFromSource(options, source);
            if (result.Errors.HasErrors)
                throw new Exception(string.Join("; ", result.Errors.Cast<CompilerError>().Select(e => e.ToString())));
            Type type = result.CompiledAssembly.GetType("Compuertas");
            object instance = Activator.CreateInstance(type);
            var fila = (Dictionary<string, object>)type.GetField("Fila").GetValue(instance);
            fila["EsOrdenDevolucion"] = true;
            fila["estadoSri"] = "PROVIDENCIA";
            foreach (string crm in new[] { "PROVIDENCIA", "CONTESTACION" })
                foreach (string liq in new[] { "", "PENDIENTE", "ACEPTADA", "PAGADA" })
                {
                    fila["estadoCrm"] = crm;
                    fila["EstadoLiquidacion"] = liq;
                    bool actual = (bool)type.GetMethod("Finalizar").Invoke(instance, null);
                    Check(actual == (crm == "CONTESTACION" && (liq == "ACEPTADA" || liq == "PAGADA")), "Visible real de Finalizar: " + crm + "/" + liq);
                }
            foreach (bool validada in new[] { false, true })
                foreach (string estado in new[] { "PROVIDENCIA", "CONTESTACION" })
                {
                    bool actual = (bool)type.GetMethod("Liquidar").Invoke(instance, new object[] { validada, estado, "PROVIDENCIA" });
                    Check(actual == (validada && estado == "CONTESTACION"), "Liquidar real: " + estado + "/validada=" + validada);
                }
        }
    }

    private static void Registrar(int sec, int usuario)
    {
        ResolucionDefinitivaService.RegistrarResolucionDefinitiva(sec, "RES-123", DateTime.Today, 10m, 12m, 0m, 12m, "BANCO", null, usuario);
    }
}
