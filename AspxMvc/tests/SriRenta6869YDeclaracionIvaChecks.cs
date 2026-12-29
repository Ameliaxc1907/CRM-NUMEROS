using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

class SriRenta6869YDeclaracionIvaChecks
{
    static void Assert(bool cond, string msg)
    {
        if (!cond) throw new Exception("ASSERTION FAILED: " + msg);
    }

    static void Main()
    {
        Assembly asm = typeof(AspxMvc.GestionTributaria.RentaRetencionesRevisionService).Assembly;

        // 1. Verificar NormalizarIdentificacionConsultaSri69 (cédula 10 dígitos -> +001 para 69, rechazada para 68)
        Type revType = asm.GetType("AspxMvc.GestionTributaria.RentaRetencionesRevisionService", true);
        MethodInfo normMethod = revType.GetMethod("NormalizarIdentificacionConsultaSri69", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
        Assert(normMethod != null, "Debe existir NormalizarIdentificacionConsultaSri69");

        string ruc69 = (string)normMethod.Invoke(null, new object[] { "1710034065", 69 });
        Assert(ruc69 == "1710034065001", "Servicio 69 debe agregar 001 a cédula de 10 dígitos. Obtenido: " + ruc69);

        string ruc68 = (string)normMethod.Invoke(null, new object[] { "1710034065", 68 });
        Assert(string.IsNullOrEmpty(ruc68), "Servicio 68 no debe aceptar cédula de 10 dígitos. Obtenido: " + ruc68);

        // 2. Verificar clasificación de XML mixto (codigo=1 Renta, codigo=2 IVA, codigo=6 ISD)
        string clave = "1503202507179001691900120010010000001231234567811";
        string mixedXml = string.Format(@"<?xml version=""1.0"" encoding=""UTF-8""?>
<autorizacion>
  <estado>AUTORIZADO</estado>
  <numeroAutorizacion>{0}</numeroAutorizacion>
  <comprobante><![CDATA[<?xml version=""1.0"" encoding=""UTF-8""?>
<comprobanteRetencion id=""comprobante"" version=""1.0.0"">
  <infoTributaria>
    <razonSocial>AGENTE MIXTO SA</razonSocial>
    <ruc>1790016919001</ruc>
    <claveAcceso>{0}</claveAcceso>
    <codDoc>07</codDoc>
    <estab>001</estab>
    <ptoEmi>001</ptoEmi>
    <secuencial>000000123</secuencial>
  </infoTributaria>
  <infoCompRetencion>
    <fechaEmision>15/03/2025</fechaEmision>
    <identificacionSujetoRetenido>1710034065001</identificacionSujetoRetenido>
    <periodoFiscal>03/2025</periodoFiscal>
  </infoCompRetencion>
  <impuestos>
    <impuesto><codigo>1</codigo><codigoRetencion>312</codigoRetencion><baseImponible>1000.00</baseImponible><porcentajeRetener>1.75</porcentajeRetener><valorRetenido>17.50</valorRetenido></impuesto>
    <impuesto><codigo>2</codigo><codigoRetencion>9</codigoRetencion><baseImponible>150.00</baseImponible><porcentajeRetener>30.00</porcentajeRetener><valorRetenido>45.00</valorRetenido></impuesto>
    <impuesto><codigo>6</codigo><codigoRetencion>4580</codigoRetencion><baseImponible>200.00</baseImponible><porcentajeRetener>5.00</porcentajeRetener><valorRetenido>10.00</valorRetenido></impuesto>
  </impuestos>
</comprobanteRetencion>]]></comprobante>
</autorizacion>", clave);

        Type genType = asm.GetType("AspxMvc.GestionTributaria.RentaDocumentosGeneracionService", true);
        MethodInfo extraerRenta = genType.GetMethod("ExtraerRetencionesRentaDesdeXmlContenido", BindingFlags.Static | BindingFlags.Public);
        Assert(extraerRenta != null, "Debe existir ExtraerRetencionesRentaDesdeXmlContenido");

        var filasRentaObj = extraerRenta.Invoke(null, new object[] { mixedXml, clave, "1710034065", 2025 });
        var filasRenta = ((System.Collections.IEnumerable)filasRentaObj).Cast<object>().ToList();
        Assert(filasRenta.Count == 1, "XML mixto debe extraer exactamente 1 línea de Renta (codigo=1), excluyendo IVA (2) e ISD (6). Count=" + filasRenta.Count);

        decimal valRet = (decimal)filasRenta[0].GetType().GetProperty("ValorRetenido").GetValue(filasRenta[0]);
        Assert(valRet == 17.50m, "ValorRetenido de Renta debe ser 17.50. Obtenido: " + valRet);

        // 3. Verificar que el XML original en disco conserva IVA y Renta para Declaración de IVA
        string tempRoot = Path.Combine(Path.GetTempPath(), "CrmStage444Tests_" + Guid.NewGuid().ToString("N"));
        string dirSri = Path.Combine(tempRoot, "App_Data", "SriRecibidos", "1710034065001");
        Directory.CreateDirectory(dirSri);
        string xmlPath = Path.Combine(dirSri, clave + ".xml");
        File.WriteAllText(xmlPath, mixedXml, Encoding.UTF8);

        try
        {
            MethodInfo obtenerPorEj = genType.GetMethod("ObtenerRetencionesRentaPorEjercicio", BindingFlags.Static | BindingFlags.Public);
            var listaEj = ((System.Collections.IEnumerable)obtenerPorEj.Invoke(null, new object[] { 0, "1710034065", 2025, tempRoot })).Cast<object>().ToList();
            Assert(listaEj.Count == 1, "ObtenerRetencionesRentaPorEjercicio debe leer carpeta 001 desde cédula 10 dígitos.");

            Type xmlCacheType = asm.GetType("AspxMvc.Clases.SriComprobantesXmlCache", true);
            MethodInfo construirComp = xmlCacheType.GetMethod("ConstruirComprobanteDesdeArchivo", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            object compObj = construirComp.Invoke(null, new object[] { xmlPath });
            Assert(compObj != null, "SriComprobantesXmlCache.ConstruirComprobanteDesdeArchivo debe parsear el XML mixto.");
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, true); } catch { }
        }

        Console.WriteLine("ALL CRM STAGE 4.44 CHECKS PASSED (100%).");
    }
}
