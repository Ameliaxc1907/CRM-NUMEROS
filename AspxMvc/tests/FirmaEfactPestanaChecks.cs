using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AspxMvc.Clases;
using AspxMvc.Controls;
using Newtonsoft.Json.Linq;

public static class FirmaEfactPestanaChecks
{
    private static int _passedChecks = 0;

    private static void Assert(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException("FALLO EN VERIFICACIÓN: " + message);
        }
        _passedChecks++;
        Console.WriteLine("  [OK] " + message);
    }

    public static int Main(string[] args)
    {
        try
        {
            Console.WriteLine("Iniciando suite de comprobaciones para pestaña y solicitud Efact en Firma Electrónica...");
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string projectRoot = Path.GetFullPath(Path.Combine(baseDir, "..", ".."));
            if (!File.Exists(Path.Combine(projectRoot, "Controls", "FirmaElectronicaVentaPanel.ascx")))
            {
                // Fallback a ruta relativa simple
                projectRoot = Directory.GetCurrentDirectory();
            }

            VerificarMarcadoAscx(projectRoot);
            VerificarLogicaPersonaNatural();
            VerificarLogicaPersonaNaturalConRuc();
            VerificarPreparacionPayloadEfact();

            Console.WriteLine("\nRESULTADO: {0} comprobaciones ejecutadas exitosamente. 0 errores.", _passedChecks);
            return 0;
        }
        catch (Exception ex)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine("\nERROR EN SUITE: " + ex.Message);
            Console.ResetColor();
            return 1;
        }
    }

    private static void VerificarMarcadoAscx(string projectRoot)
    {
        Console.WriteLine("\n--- 1. Comprobaciones de Marcado y Estética CRM en ascx ---");
        string ascxPath = Path.Combine(projectRoot, "Controls", "FirmaElectronicaVentaPanel.ascx");
        Assert(File.Exists(ascxPath), "El archivo FirmaElectronicaVentaPanel.ascx existe.");

        string markup = File.ReadAllText(ascxPath);

        // Estética corporativa azul
        Assert(markup.Contains("#0284c7") && markup.Contains("#0369a1") && markup.Contains("#e0f2fe"),
            "Conserva la paleta corporativa azul de Numérica (#0284c7, #0369a1, #e0f2fe).");

        // Step bar
        Assert(markup.Contains("fe-steps-nav-bar") && markup.Contains("feStepTab1") && markup.Contains("feStepTab2"),
            "Incluye la barra de navegación entre pasos (Step 1 y Step 2).");

        // Contenedores
        Assert(markup.Contains("id=\"fePaso1Container\"") && markup.Contains("id=\"fePaso2Container\""),
            "Contiene ambos contenedores de paso (fePaso1Container y fePaso2Container).");

        // Botón Siguiente seguro
        Assert(markup.Contains("id=\"feBtnSiguientePaso1\"") && markup.Contains("onclick=\"feAvanzarASolicitudEfact(); return false;\""),
            "El botón 'Siguiente: Solicitud Efact' navega limpiamente sin enviar formulario ni crear venta accidental.");

        // Botón Anterior
        Assert(markup.Contains("onclick=\"feCambiarPaso(1); return false;\""),
            "Incluye botón para volver a la pestaña de datos del titular sin recargar.");

        // Tarjetas documentales
        Assert(markup.Contains("cardDocCedulaFrontal") && markup.Contains("cardDocCedulaPosterior") && markup.Contains("cardDocSelfie"),
            "Renderiza las tarjetas obligatorias de cédula frontal, posterior y selfie biométrica.");

        // Condicionalidad de Copia de RUC en el markup inicial
        Assert(markup.Contains("id=\"cardDocRuc\" style=\"display:none;\""),
            "La tarjeta Copia de RUC está oculta por defecto para Persona Natural.");

        // Tarjeta adicional
        Assert(markup.Contains("cardDocAdicional"), "Renderiza la tarjeta de documentos adicionales opcionales.");

        // Hidden fields de Base64
        Assert(markup.Contains("hfCedulaFrontalBase64") && markup.Contains("hfCedulaPosteriorBase64") &&
               markup.Contains("hfSelfieCedulaBase64") && markup.Contains("hfRucFileBase64") &&
               markup.Contains("hfEfactPayloadJson"),
            "Contiene los campos ocultos para Base64 y JSON preparado de Efact.");
    }

    private static void VerificarLogicaPersonaNatural()
    {
        Console.WriteLine("\n--- 2. Comprobaciones Caso A: Persona Natural (Cédula) ---");
        var panel = new FirmaElectronicaVentaPanel();
        panel.SolicitanteTipo = "NATURAL_CEDULA";

        List<string> faltantes;
        bool validoSinDocs = panel.ValidarDocumentosEfact(out faltantes);
        Assert(!validoSinDocs, "Sin documentos, la validación documental falla.");
        Assert(faltantes.Contains("Documento de identificación frontal"), "Exige documento frontal.");
        Assert(faltantes.Contains("Documento de identificación posterior"), "Exige documento posterior.");
        Assert(faltantes.Contains("Selfie sosteniendo su documento de identificación"), "Exige selfie con documento.");
        Assert(!faltantes.Any(f => f.Contains("RUC")),
            "EN PERSONA NATURAL: NO se exige ni se incluye Copia de RUC en faltantes.");

        // Simular carga de documentos para Persona Natural (pixel 1x1 png válido)
        string pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        EstablecerHiddenField(panel, "hfCedulaFrontalBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaPosteriorBase64", pngBase64);
        EstablecerHiddenField(panel, "hfSelfieCedulaBase64", pngBase64);

        bool validoConDocs = panel.ValidarDocumentosEfact(out faltantes);
        Assert(validoConDocs && faltantes.Count == 0,
            "EN PERSONA NATURAL: Es válido con solo frontal, posterior y selfie, SIN exigir Copia de RUC.");
    }

    private static void VerificarLogicaPersonaNaturalConRuc()
    {
        Console.WriteLine("\n--- 3. Comprobaciones Caso B: Persona Natural con RUC ---");
        var panel = new FirmaElectronicaVentaPanel();
        panel.SolicitanteTipo = "NATURAL_RUC";

        string pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        EstablecerHiddenField(panel, "hfCedulaFrontalBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaPosteriorBase64", pngBase64);
        EstablecerHiddenField(panel, "hfSelfieCedulaBase64", pngBase64);
        EstablecerHiddenField(panel, "hfRucFileBase64", ""); // Sin RUC aún

        List<string> faltantes;
        bool validoSinRuc = panel.ValidarDocumentosEfact(out faltantes);
        Assert(!validoSinRuc, "EN PERSONA NATURAL CON RUC: Falla si no se ha cargado la Copia de RUC.");
        Assert(faltantes.Any(f => f.Contains("Copia de RUC")),
            "EN PERSONA NATURAL CON RUC: Se exige explícitamente la 'Copia de RUC'.");

        // Cargar Copia de RUC
        EstablecerHiddenField(panel, "hfRucFileBase64", pngBase64);
        bool validoConRuc = panel.ValidarDocumentosEfact(out faltantes);
        Assert(validoConRuc && faltantes.Count == 0,
            "EN PERSONA NATURAL CON RUC: Con Copia de RUC adjunta la validación resulta exitosa.");
    }

    private static void VerificarPreparacionPayloadEfact()
    {
        Console.WriteLine("\n--- 4. Comprobaciones de Preparación de Payload Efact (EfactFirmaService) ---");
        var panel = new FirmaElectronicaVentaPanel();
        panel.SolicitanteTipo = "NATURAL_RUC";
        panel.VigenciaSeleccionada = "20"; // 1 año

        // Simular controles de texto
        EstablecerTextBox(panel, "txtNumeroIdentificacion", "1722830421");
        EstablecerTextBox(panel, "txtCodigoDactilar", "B1234V5678");
        EstablecerTextBox(panel, "txtRucSolicitante", "1722830421001");
        EstablecerTextBox(panel, "txtNombres", "JUAN CARLOS");
        EstablecerTextBox(panel, "txtApellidoP", "PEREZ");
        EstablecerTextBox(panel, "txtFechaNacimiento", "1990-05-15");
        EstablecerTextBox(panel, "txtCelular", "0991234567");
        EstablecerTextBox(panel, "txtCorreo", "juan.perez@ejemplo.com");
        EstablecerTextBox(panel, "txtDireccion", "Av. Amazonas y Naciones Unidas");

        string pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        // Probar también formato data-url con prefijo para comprobar limpieza
        EstablecerHiddenField(panel, "hfCedulaFrontalBase64", "data:image/png;base64," + pngBase64);
        EstablecerHiddenField(panel, "hfCedulaPosteriorBase64", pngBase64);
        EstablecerHiddenField(panel, "hfSelfieCedulaBase64", pngBase64);
        EstablecerHiddenField(panel, "hfRucFileBase64", pngBase64);

        string mensaje;
        bool prepOk = panel.PrepararSolicitudEfact(out mensaje);
        Assert(prepOk,
            "La preparación de la solicitud Efact es válida y aprobada: " + mensaje);

        string jsonPayload = panel.ObtenerPayloadEfactJson();
        Assert(!string.IsNullOrEmpty(jsonPayload), "ObtenerPayloadEfactJson exporta el JSON estructurado sin error.");

        JObject cuerpo = JObject.Parse(jsonPayload);
        Assert((string)cuerpo["solFormatoFirma"] == "P12", "solFormatoFirma es P12.");
        Assert((string)cuerpo["solIdentificacion"] == "1722830421", "solIdentificacion es correcta.");
        Assert((string)cuerpo["solNroRuc"] == "1722830421001", "solNroRuc se incluyó para modalidad con RUC.");
        Assert((string)cuerpo["cedulaFrontalBase64"] == pngBase64, "cedulaFrontalBase64 fue limpiada de prefijos data: correctamente.");
        Assert(!string.IsNullOrEmpty((string)cuerpo["rucFileBase64"]), "rucFileBase64 está presente en el payload.");
    }

    private static void EstablecerHiddenField(FirmaElectronicaVentaPanel panel, string fieldName, string valor)
    {
        var field = typeof(FirmaElectronicaVentaPanel).GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            var hf = (System.Web.UI.WebControls.HiddenField)field.GetValue(panel);
            if (hf == null)
            {
                hf = new System.Web.UI.WebControls.HiddenField();
                field.SetValue(panel, hf);
            }
            hf.Value = valor;
        }
    }

    private static void EstablecerTextBox(FirmaElectronicaVentaPanel panel, string fieldName, string valor)
    {
        var field = typeof(FirmaElectronicaVentaPanel).GetField(fieldName,
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        if (field != null)
        {
            var tb = (System.Web.UI.WebControls.TextBox)field.GetValue(panel);
            if (tb == null)
            {
                tb = new System.Web.UI.WebControls.TextBox();
                field.SetValue(panel, tb);
            }
            tb.Text = valor;
        }
    }
}
