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
            VerificarLogicaSociedadRepresentanteLegal();
            VerificarLogicaPersonaTerceraEdad();
            VerificarReglasAutocompletadoSociedadYPersonaNatural();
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

        Assert(markup.Contains("cardDocNombramiento") && markup.Contains("cardDocConstitucion") &&
               markup.Contains("cardDocCedulaRepresentante") && markup.Contains("cardDocAutorizacion") &&
               markup.Contains("cardDocAceptacionNombramiento") && markup.Contains("cardDocVideoAceptacion"),
            "Renderiza las tarjetas documentales para Sociedad y Tercera Edad.");

        Assert(markup.Contains("hfVideoAceptacionBase64") && markup.Contains("hfNombramientoBase64") &&
               markup.Contains("hfConstitucionBase64") && markup.Contains("hfCedulaRepresentanteBase64") &&
               markup.Contains("hfAutorizacionBase64") && markup.Contains("hfAceptacionNombramientoBase64"),
            "Contiene los campos ocultos para los nuevos documentos Base64 de Sociedad y Video Tercera Edad.");

        Assert(markup.Contains("pnlInfoRepresentanteLegal") && markup.Contains("txtIdentificacionRepresentante") &&
               markup.Contains("txtNombresRepresentante") && markup.Contains("txtApellidosRepresentante"),
            "Contiene el panel y controles para los datos del representante legal.");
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

    private static void VerificarLogicaSociedadRepresentanteLegal()
    {
        Console.WriteLine("\n--- 3b. Comprobaciones Caso C: Sociedad (Representante Legal) ---");
        var panel = new FirmaElectronicaVentaPanel();
        panel.SolicitanteTipo = "REPRESENTANTE_LEGAL";

        List<string> faltantes;
        bool validoSinDocs = panel.ValidarDocumentosEfact(out faltantes);
        Assert(!validoSinDocs, "EN SOCIEDAD: Sin documentos la validación debe fallar.");
        Assert(faltantes.Contains("Copia de RUC"), "Exige Copia de RUC para Sociedad.");
        Assert(faltantes.Contains("Nombramiento del representante"), "Exige Nombramiento.");
        Assert(faltantes.Contains("Constitución de la compañía"), "Exige Constitución.");
        Assert(faltantes.Contains("Documento de identificación del representante legal"), "Exige ID Representante.");
        Assert(faltantes.Contains("Autorización del representante"), "Exige Autorización.");
        Assert(faltantes.Contains("Aceptación de nombramiento"), "Exige Aceptación de Nombramiento.");

        string pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        EstablecerHiddenField(panel, "hfCedulaFrontalBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaPosteriorBase64", pngBase64);
        EstablecerHiddenField(panel, "hfSelfieCedulaBase64", pngBase64);
        EstablecerHiddenField(panel, "hfRucFileBase64", pngBase64);
        EstablecerHiddenField(panel, "hfNombramientoBase64", pngBase64);
        EstablecerHiddenField(panel, "hfConstitucionBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaRepresentanteBase64", pngBase64);
        EstablecerHiddenField(panel, "hfAutorizacionBase64", pngBase64);
        EstablecerHiddenField(panel, "hfAceptacionNombramientoBase64", pngBase64);

        bool validoConDocs = panel.ValidarDocumentosEfact(out faltantes);
        Assert(validoConDocs && faltantes.Count == 0,
            "EN SOCIEDAD: Con los 6 documentos corporativos y 3 biométricos cargados, la validación documental resulta exitosa.");
    }

    private static void VerificarLogicaPersonaTerceraEdad()
    {
        Console.WriteLine("\n--- 3c. Comprobaciones Caso D: Persona de Tercera Edad (>= 65 años) ---");
        var panel = new FirmaElectronicaVentaPanel();
        panel.SolicitanteTipo = "NATURAL_CEDULA";

        string pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        EstablecerHiddenField(panel, "hfCedulaFrontalBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaPosteriorBase64", pngBase64);
        EstablecerHiddenField(panel, "hfSelfieCedulaBase64", pngBase64);

        // Persona menor de 65 años (ej. nacida en 1995)
        EstablecerTextBox(panel, "txtFechaNacimiento", "1995-03-20");
        Assert(!panel.EsTerceraEdad(), "Nacida en 1995 NO es tercera edad.");
        List<string> faltantes;
        bool validoJoven = panel.ValidarDocumentosEfact(out faltantes);
        Assert(validoJoven && !faltantes.Any(f => f.Contains("Video")),
            "Menor de 65 años NO requiere Video de aceptación.");

        // Persona de tercera edad (>= 65 años, ej. nacida en 1950)
        EstablecerTextBox(panel, "txtFechaNacimiento", "1950-01-15");
        Assert(panel.EsTerceraEdad(), "Nacida en 1950 SÍ es tercera edad (>= 65 años).");
        bool validoSinVideo = panel.ValidarDocumentosEfact(out faltantes);
        Assert(!validoSinVideo, "Persona de tercera edad sin video debe fallar validación.");
        Assert(faltantes.Any(f => f.Contains("Video de aceptación")),
            "Se exige explícitamente 'Video de aceptación' para persona de tercera edad.");

        // Cargar video de aceptación en Base64
        EstablecerHiddenField(panel, "hfVideoAceptacionBase64", pngBase64);
        bool validoConVideo = panel.ValidarDocumentosEfact(out faltantes);
        Assert(validoConVideo && faltantes.Count == 0,
            "Persona de tercera edad con video cargado es aprobada exitosamente.");
    }

    private static void VerificarReglasAutocompletadoSociedadYPersonaNatural()
    {
        Console.WriteLine("\n--- 3d. Comprobaciones Reglas Autocompletado (Sociedad vs Persona Natural) ---");
        var panel = new FirmaElectronicaVentaPanel();

        // Verificar que en REPRESENTANTE_LEGAL, si se simulan campos de la empresa y del representante, se empaquetan en el JSON de Efact
        panel.SolicitanteTipo = "REPRESENTANTE_LEGAL";
        panel.VigenciaSeleccionada = "20";

        EstablecerTextBox(panel, "txtNumeroIdentificacion", "1722830421");
        EstablecerTextBox(panel, "txtNombres", "JUAN CARLOS");
        EstablecerTextBox(panel, "txtApellidoP", "PEREZ");
        EstablecerTextBox(panel, "txtEmpresaRuc", "1790012345001");
        EstablecerTextBox(panel, "txtEmpresaRazonSocial", "CORPORACION EJEMPLO CIA LTDA");
        EstablecerTextBox(panel, "txtEmpresaCargo", "GERENTE GENERAL");
        EstablecerTextBox(panel, "txtEmpresaDepartamento", "DIRECCION GENERAL");
        EstablecerTextBox(panel, "txtEmpresaMotivo", "TRAMITES TRIBUTARIOS");

        EstablecerTextBox(panel, "txtIdentificacionRepresentante", "1722830421");
        EstablecerTextBox(panel, "txtNombresRepresentante", "JUAN CARLOS");
        EstablecerTextBox(panel, "txtApellidosRepresentante", "PEREZ GOMEZ");

        string pngBase64 = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";
        EstablecerHiddenField(panel, "hfCedulaFrontalBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaPosteriorBase64", pngBase64);
        EstablecerHiddenField(panel, "hfSelfieCedulaBase64", pngBase64);
        EstablecerHiddenField(panel, "hfRucFileBase64", pngBase64);
        EstablecerHiddenField(panel, "hfNombramientoBase64", pngBase64);
        EstablecerHiddenField(panel, "hfConstitucionBase64", pngBase64);
        EstablecerHiddenField(panel, "hfCedulaRepresentanteBase64", pngBase64);
        EstablecerHiddenField(panel, "hfAutorizacionBase64", pngBase64);
        EstablecerHiddenField(panel, "hfAceptacionNombramientoBase64", pngBase64);

        string msg;
        bool prepOk = panel.PrepararSolicitudEfact(out msg);
        Assert(prepOk, "Preparación Efact para Sociedad es exitosa: " + msg);

        string json = panel.ObtenerPayloadEfactJson();
        JObject obj = JObject.Parse(json);
        Assert((string)obj["solTipoPersona"] == "JURIDICA", "solTipoPersona es JURIDICA para Representante Legal.");
        Assert((string)obj["solNroRuc"] == "1790012345001", "solNroRuc contiene el RUC de la empresa.");
        Assert((string)obj["solCompanyName"] == "CORPORACION EJEMPLO CIA LTDA", "solCompanyName contiene razón social de la empresa.");
        Assert((string)obj["solDepartment"] == "DIRECCION GENERAL", "solDepartment contiene departamento.");
        Assert((string)obj["solPosition"] == "GERENTE GENERAL", "solPosition contiene cargo.");
        Assert((string)obj["solReason"] == "TRAMITES TRIBUTARIOS", "solReason contiene motivo.");
        Assert((string)obj["solIdentificationManager"] == "1722830421", "solIdentificationManager contiene cédula de representante.");
        Assert((string)obj["solNamesManager"] == "JUAN CARLOS", "solNamesManager contiene nombres de representante.");
        Assert((string)obj["solLastNameManager"] == "PEREZ GOMEZ", "solLastNameManager contiene apellidos de representante.");
        Assert(!string.IsNullOrEmpty((string)obj["nombramientoBase64"]), "nombramientoBase64 incluido en payload.");
        Assert(!string.IsNullOrEmpty((string)obj["constitucionBase64"]), "constitucionBase64 incluido en payload.");
        Assert(!string.IsNullOrEmpty((string)obj["cedulaRepresentanteBase64"]), "cedulaRepresentanteBase64 incluido en payload.");
        Assert(!string.IsNullOrEmpty((string)obj["autorizacionBase64"]), "autorizacionBase64 incluido en payload.");
        Assert(!string.IsNullOrEmpty((string)obj["aceptacionNombramientoBase64"]), "aceptacionNombramientoBase64 incluido en payload.");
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
