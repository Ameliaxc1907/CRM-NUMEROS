using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;

namespace AspxMvc.GestionTributaria
{
    public sealed class HerenciaDocumento
    {
        public string Modalidad { get; set; } = "HERENCIA";
        public int PasoActual { get; set; } = 1;
        public int VersionFlujo { get; set; }
        public int? EjercicioFiscal { get; set; }
        public decimal? ImpuestoPagar { get; set; }
        public decimal? TotalPagar { get; set; }
        public Dictionary<string, string> Datos { get; set; } = new Dictionary<string, string>();
        public Dictionary<string, List<HerenciaFila>> Tablas { get; set; } = new Dictionary<string, List<HerenciaFila>>();
        public Dictionary<string, decimal> Totales { get; set; } = new Dictionary<string, decimal>();
        public decimal BaseGravada { get; set; }
        public decimal? ImpuestoCalculado { get; set; }
        public decimal? Reduccion { get; set; }
        public decimal? ImpuestoCausado { get; set; }
        public string AvisoCalculo { get; set; }
        public bool DeclaradoSri { get; set; }
        public string FechaSri { get; set; }
        public string ComprobanteSri { get; set; }
    }

    public sealed class HerenciaFila
    {
        public Dictionary<string, string> Campos { get; set; } = new Dictionary<string, string>();
        public decimal ValorTotal { get; set; }
        public decimal Cuota { get; set; } = 100m;
        public decimal Porcion { get; set; }
    }

    public sealed class HerenciaCampo
    {
        public string Nombre { get; set; }
        public string Etiqueta { get; set; }
        public string Tipo { get; set; }
        public string Condicion { get; set; }
        public string[] Opciones { get; set; }
        public bool Multiple { get; set; }
        public HerenciaCampo(string nombre, string etiqueta, string tipo = "text", string condicion = "")
        { Nombre = nombre; Etiqueta = etiqueta; Tipo = tipo; Condicion = condicion; }
    }

    public sealed class HerenciaTabla
    {
        public string Codigo { get; set; }
        public string Titulo { get; set; }
        public string EtiquetaValor { get; set; }
        public HerenciaCampo[] Campos { get; set; }
        public HerenciaTabla(string codigo, string titulo, string valor, params HerenciaCampo[] campos)
        { Codigo = codigo; Titulo = titulo; EtiquetaValor = valor; Campos = campos; }
    }

    public static class HerenciaStore
    {
        // Fuente: INFORMACION PARA DECLARAR HERENCIAS.xlsx, hojas Lista y Tabla.
        public static readonly Dictionary<string, string[]> Catalogos = new Dictionary<string, string[]> {
            { "A", new[] { "Cedula", "Pasaporte", "Identificacion del exterior" } },
            { "B", new[] { "Hijo", "Padre", "Madre", "Cónyuge", "Hermano", "Sobrino", "Otros", "Ninguno" } },
            { "D", new[] { "Cedula", "Pasaporte", "Identificacion del exterior", "RUC" } },
            { "E", new[] { "Soltero", "Casado", "Divorciado", "Viudo", "Unión libre" } },
            { "F", new[] { "Ecuador", "Exterior" } },
            { "G", new[] { "Casa", "Departamento", "Terreno", "Oficina", "Local comercial", "Almacenera o bodega", "Propiedad rural", "Otros" } },
            { "H", new[] { "Vehículo motorizado terrestre", "Naves", "Aeronaves" } },
            { "I", new[] { "Efectivo y equivalentes al efectivo", "Cuenta de ahorros", "Cuenta corriente", "Certificado de depósito a plazo", "Bonos, obligaciones y otros instrumentos de deuda", "Carta de crédito", "Acreencias por obligaciones civiles", "Otros" } },
            { "J", new[] { "Acciones y participaciones", "Derechos en sociedades", "Fondos de inversión", "Fideicomisos", "Otros derechos representativos de capital" } },
            { "K", new[] { "Muebles y enseres", "Obras de arte y joyas", "Maquinaria y equipo", "Activo biológico (incluye semovientes)", "Plusvalía o goodwill, marcas, patentes, otros", "Otros no especificados" } },
            { "L", new[] { "Gastos de última enfermedad", "Gastos funerales", "Derechos de Albacea", "Apertura sucesión", "Publicación de testamento" } },
            { "M", new[] { "Deuda hipotecaria (sin seguro de desgravamen)", "Deuda prendaria", "Letra de cambio", "Pagaré", "Deuda testamentaria", "Impuestos", "Otros" } }
        };

        // SRI: NAC-DGERCGC22-00000058, 23-00000036, 24-00000041 y 25-00000043.
        // Columnas: fracción básica, exceso hasta, impuesto fracción básica, tasa excedente.
        public static readonly Dictionary<int, decimal[][]> Tarifas = new Dictionary<int, decimal[][]> {
            { 2023, new[] {
                new[] { 0m, 75402m, 0m, 0m }, new[] { 75402m, 150803m, 0m, .05m },
                new[] { 150803m, 301607m, 3770m, .10m }, new[] { 301607m, 452442m, 18850m, .15m },
                new[] { 452442m, 603266m, 41476m, .20m }, new[] { 603266m, 754069m, 71641m, .25m },
                new[] { 754069m, 904852m, 109341m, .30m }, new[] { 904852m, decimal.MaxValue, 154576m, .35m } } },
            { 2024, new[] {
                new[] { 0m, 76558m, 0m, 0m }, new[] { 76558m, 153115m, 0m, .05m },
                new[] { 153115m, 306231m, 3828m, .10m }, new[] { 306231m, 459379m, 19139m, .15m },
                new[] { 459379m, 612515m, 42112m, .20m }, new[] { 612515m, 765630m, 72739m, .25m },
                new[] { 765630m, 918725m, 111018m, .30m }, new[] { 918725m, decimal.MaxValue, 156946m, .35m } } },
            { 2026, new[] {
                new[] { 0m, 78527m, 0m, 0m }, new[] { 78527m, 157053m, 0m, .05m },
                new[] { 157053m, 314108m, 3926m, .10m }, new[] { 314108m, 471193m, 19632m, .15m },
                new[] { 471193m, 628268m, 43195m, .20m }, new[] { 628268m, 785321m, 74609m, .25m },
                new[] { 785321m, 942353m, 113873m, .30m }, new[] { 942353m, decimal.MaxValue, 160982m, .35m } } },
            { 2025, new[] {
                new[] { 0m, 77708m, 0m, 0m }, new[] { 77708m, 155416m, 0m, .05m },
                new[] { 155416m, 310833m, 3885.39m, .10m }, new[] { 310833m, 466281m, 19427.08m, .15m },
                new[] { 466281m, 621718m, 42744.33m, .20m }, new[] { 621718m, 777134m, 73831.83m, .25m },
                new[] { 777134m, 932529m, 112685.76m, .30m }, new[] { 932529m, decimal.MaxValue, 159304.28m, .35m } } }
        };

        public static decimal? CalcularImpuesto(int anio, decimal baseGravada, out string aviso)
        {
            aviso = "";
            if (baseGravada < 0) throw new InvalidOperationException("Base gravada inválida.");
            decimal[][] rangos;
            if (!Tarifas.TryGetValue(anio, out rangos)) { aviso = "Ejercicio " + anio + " sin tabla tributaria soportada."; return null; }
            var rango = rangos.First(r => baseGravada <= r[1]);
            return Redondear(rango[2] + (baseGravada - rango[0]) * rango[3]);
        }
        public static readonly HerenciaCampo[] CamposDatos = {
            new HerenciaCampo("TipoId", "Tipo de identificación", "text", "HERENCIA"), new HerenciaCampo("NumeroId", "Número de identificación", "text", "HERENCIA"),
            new HerenciaCampo("Nombres", "Nombres del fallecido", "text", "HERENCIA"), new HerenciaCampo("EstadoCivil", "Estado civil", "text", "HERENCIA"),
            new HerenciaCampo("FechaDefuncion", "Fecha de defunción", "date", "HERENCIA"),
            new HerenciaCampo("FechaAceptacion", "Fecha de aceptación expresa o tácita de herencia / legado", "date", "ACEPTACION"),
            new HerenciaCampo("FechaDonacion", "Fecha de escritura, acto o contrato de donación", "date", "DONACION"),
            new HerenciaCampo("TipoDeclaracion", "Tipo de declaración") { Opciones = new[] { "ORIGINAL", "SUSTITUTIVA" } },
            new HerenciaCampo("InformarValores", "¿Requiere informar valores en su declaración de este período?", "sino"),
            new HerenciaCampo("Parentesco", "Informe su parentesco con el fallecido / donante"), new HerenciaCampo("Discapacidad", "¿Para el período a declarar pertenece al grupo prioritario: persona con discapacidad?", "sino", "HERENCIA"),
            new HerenciaCampo("PorcentajeDiscapacidad", "Porcentaje de discapacidad", "percent", "Discapacidad"),
            new HerenciaCampo("Testamento", "¿Existe testamento?", "sino", "HERENCIA"),
            new HerenciaCampo("FechaTestamento", "Fecha de testamento", "date", "Testamento"),
            new HerenciaCampo("TotalHerederos", "Total herederos / legatarios", "integer", "HERENCIA"),
            new HerenciaCampo("MantieneRepresentante", "¿Usted mantiene un representante como TUTOR, CURADOR o APODERADO?", "sino"),
            new HerenciaCampo("Representante", "Sujeto declarante / tipo de representante", "representante", "MantieneRepresentante"),
            new HerenciaCampo("TipoIdRepresentante", "Tipo identificación representante", "text", "Representante"),
            new HerenciaCampo("NumeroIdRepresentante", "Número identificación representante", "text", "Representante"),
            new HerenciaCampo("NombresRepresentante", "Razón social / nombres representante", "text", "Representante"),
            new HerenciaCampo("BienesExterior", "¿Va a declarar bienes o derechos del exterior?", "sino"),
            new HerenciaCampo("SucesionIndivisa", "¿Los bienes o derechos heredados o legados son administrados por una sucesión indivisa?", "sino", "HERENCIA"),
            new HerenciaCampo("RucSucesion", "RUC sucesión indivisa", "text", "SucesionIndivisa"),
            new HerenciaCampo("DenominacionSucesion", "Denominación de la sucesión indivisa", "text", "SucesionIndivisa"),
            new HerenciaCampo("HijoMenor", "623 · Hijo menor de edad al hecho generador", "sino", "HIJO"),
            new HerenciaCampo("ConyugeSinHijos", "527 · Cónyuge superviviente sin hijos con acceso a la masa hereditaria", "sino", "CONYUGE_HISTORICO"),
            new HerenciaCampo("Retenciones731", "731 · Retenciones locales por donaciones", "money", "DONACION"),
            new HerenciaCampo("CreditoExterior732", "732 · Impuesto pagado en el exterior por el mismo hecho generador", "money", "BienesExterior"),
            new HerenciaCampo("LimiteCreditoExterior", "Impuesto generado en Ecuador por esos incrementos del exterior (verificado en SRI)", "money", "BienesExterior"),
            new HerenciaCampo("PresuncionDonacion", "Transferencia con intervención de terceros en presunción de donación", "sino", "DONACION"),
            new HerenciaCampo("Municipal733", "733 · Impuestos municipales pagados por esa transferencia", "money", "PresuncionDonacion"),
            new HerenciaCampo("PagoPrevio890", "890 · Pago previo informativo", "money", "SUSTITUTIVA"),
            new HerenciaCampo("Imputacion897", "897 · Pago previo imputado a interés (SRI)", "money", "SUSTITUTIVA"),
            new HerenciaCampo("Imputacion898", "898 · Pago previo imputado a impuesto (SRI)", "money", "SUSTITUTIVA"),
            new HerenciaCampo("Imputacion899", "899 · Pago previo imputado a multa (SRI)", "money", "SUSTITUTIVA"),
            new HerenciaCampo("Interes903", "903 · Interés pendiente determinado por SRI", "money"),
            new HerenciaCampo("Multa904", "904 · Multa pendiente determinada por SRI", "money")
        };

        // SRI, catálogo de países (Tabla 3, ficha técnica ADI). Solo residencia del donante.
        public static readonly string[] PaisesDonantes = {
            "AFGANISTAN", "AGUAS INTERNACIONALES", "ALBANIA", "ALBORAN Y PEREJIL", "ALEMANIA", "ALTO VOLTA",
            "AMERICAN SAMOA", "ANDORRA", "ANGOLA", "ANGUILA", "ANTIGUA Y BARBUDA", "ANTILLAS HOLANDESAS",
            "ARABIA SAUDITA", "ARGELIA", "ARGENTINA", "ARMENIA", "ARUBA", "AUSTRALIA",
            "AUSTRIA", "AZERBAIJAN", "ÅLAND ISLANDS", "BAHAMAS", "BAHREIN", "BANGLADESH",
            "BARBADOS", "BELARUS", "BELGICA", "BELICE", "BENIN", "BERMUDA",
            "BIELORRUSIA", "BOLIVIA", "BOSNIA Y HERZEGOVINA", "BOTSWANA", "BOUVET ISLAND", "BRASIL",
            "BRUNEI DARUSSALAM", "BULGARIA", "BURKINA FASO", "BURUNDI", "BUTAN", "CABO VERDE",
            "CAMBOYA", "CAMERUN", "CANADA", "CANARIAS ISLAS", "CHAD", "CHILE",
            "CHINA POPULAR", "CHIPRE", "COLOMBIA", "COMORAS", "CONGO", "COREA DEL SUR",
            "COREA NORTE", "COSTA DE MARFIL", "COSTA RICA", "COTE DÍVOIRE", "CROACIA", "CUBA",
            "CURAZAO", "CYPRUS", "DINAMARCA", "DJIBOUTI", "DOMINICA", "ECUADOR",
            "EGIPTO", "EL SALVADOR", "EMIRATOS ARABES UNIDOS", "ERITREA", "ESLOVAQUIA", "ESLOVENIA",
            "ESPAÑA", "ESTADOS UNIDOS", "ESTONIA", "ETIOPIA", "FALKLAND ISLANDS", "FIJI",
            "FILIPINAS", "FINLANDIA", "FRANCIA", "FRENCH SOUTHERN TERRITORIES", "GABON", "GAMBIA",
            "GEORGIA", "GHANA", "GIBRALTAR", "GRANADA", "GRECIA", "GROENLANDIA",
            "GUADALUPE", "GUAM", "GUATEMALA", "GUERNSEY", "GUINEA", "GUINEA ECUATORIAL",
            "GUINEA-BISSAU", "GUYANA", "GUYANA FRANCESA", "HAITI", "HONDURAS", "HONG KONG",
            "HUNGRIA", "INDIA", "INDONESIA", "IRAK", "IRAN (REPUBLICA ISLAMICA)", "IRLANDA",
            "ISLANDIA", "ISLAS CAIMAN", "ISLAS COCOS (KEELING)", "ISLAS COOK", "ISLAS FAROE", "ISLAS HEARD Y MCDONALD",
            "ISLAS NAVIDAD", "ISLAS VIRGENES (BRITANICAS)", "ISLE OF MAN", "ISRAEL", "ITALIA", "JAMAICA",
            "JAPON", "JERSEY", "JOHNSTON ISLA", "JORDANIA", "KAZAJSTAN", "KENIA",
            "KIRGUIZISTAN", "KIRIBATI", "KUWAIT", "LAOS, REP. POP. DEMOC.", "LATVIA", "LESOTHO",
            "LETONIA", "LIBANO", "LIBERIA", "LIBIA", "LIECHTENSTEIN", "LITUANIA",
            "LUXEMBURGO", "MACAO", "MACEDONIA", "MADAGASCAR", "MALASIA", "MALAWI",
            "MALDIVAS", "MALI", "MALTA", "MALVINAS ISLAS", "MARRUECOS", "MARSHALL ISLAS",
            "MARTINICA", "MAURICIO", "MAURITANIA", "MAYOTTE", "MEXICO", "MICRONESIA",
            "MIDWAY ISLAS", "MOLDOVA", "MONACO", "MONGOLIA (MANCHURIA)", "MONTSERRAT ISLA", "MOROCCO",
            "MOZAMBIQUE", "MYANMAR (BURMA)", "NAMIBIA", "NAURU", "NEPAL", "NICARAGUA",
            "NIGER", "NIGERIA", "NIUE ISLA", "NORFOLK ISLA", "NORTHERN MARIANA ISL", "NORUEGA",
            "NUEVA CALEDONIA", "NUEVA ZELANDA", "OMAN", "PAISES BAJOS (HOLANDA)", "PAKISTAN", "PALAO (BELAU) ISLAS",
            "PALESTINA", "PANAMA", "PAPUA NUEVA GUINEA", "PARAGUAY", "PERU", "PITCAIRN, ISLA",
            "POLINESIA FRANCESA", "POLONIA", "PORTUGAL", "PUERTO RICO", "QATAR", "REINO UNIDO",
            "REPUBLICA CENTROAFRICANA", "REPUBLICA CHECA", "REPUBLICA DOMINICANA", "REUNION", "RUMANIA", "RUSIA",
            "RWANDA", "SAHARA OCCIDENTAL", "SALOMON ISLAS", "SAMOA OCCIDENTAL", "SAN CRISTOBAL Y NEVIS", "SAN MARINO",
            "SAN VICENTE Y LAS GRANAD.", "SANTA ELENA", "SANTA LUCIA", "SANTO TOME Y PRINCIPE", "SENEGAL", "SERBIA",
            "SEYCHELLES", "SIERRA LEONA", "SINGAPUR", "SIRIA", "SOMALIA", "SRI LANKA (CEILAN)",
            "ST. PIERRE AND MIQUE", "SUDAFRICA (CISKEI)", "SUDAN", "SUECIA", "SUIZA", "SURINAM",
            "SWAZILANDIA", "SYRIAN ARAB REPUBLIC", "TAILANDIA", "TAIWAN (CHINA)", "TAJIKISTAN", "TANZANIA",
            "TERRITORIO ANTARTICO BRITANICO", "TERRITORIO BRITANICO OCEANO IN", "TIMOR DEL ESTE", "TOGO", "TOKELAI", "TONGA",
            "TRINIDAD Y TOBAGO", "TUNEZ", "TURCAS Y CAICOS ISLAS", "TURKMENISTAN", "TURQUIA", "TUVALU",
            "UCRANIA", "UGANDA", "URUGUAY", "UZBEKISTAN", "VANUATU", "VATICANO (SANTA SEDE)",
            "VENEZUELA", "VIETNAM", "VIRGENES,ISLAS(NORT.AMER.)", "WAKE ISLA", "WALLIS Y FUTUNA, ISLAS", "YEMEN",
            "YUGOSLAVIA", "ZAIRE", "ZAMBIA", "ZIMBABWE (RHODESIA)",
        };

        public static readonly HerenciaTabla[] Tablas = {
            new HerenciaTabla("DON", "Identificación de los donantes", "",
                new HerenciaCampo("TipoId", "Tipo de identificación") { Opciones = new[] { "RUC", "Cédula", "Pasaporte", "ID tributaria del exterior" } }, new HerenciaCampo("NumeroId", "Identificación"), new HerenciaCampo("Nombres", "Nombres / razón social"),
                new HerenciaCampo("PaisResidencia", "País de residencia") { Opciones = PaisesDonantes }, new HerenciaCampo("FechaEscritura", "Fecha de escritura, acto o contrato", "date"),
                new HerenciaCampo("UbicacionNotaria", "Ubicación de la notaría") { Opciones = new[] { "Ecuador", "Exterior", "No aplica" } },
                new HerenciaCampo("PaisNotaria", "País de la notaría"), new HerenciaCampo("CantonNotaria", "Cantón de la notaría"), new HerenciaCampo("NumeroNotaria", "Número de la notaría", "integer")),
            new HerenciaTabla("331", "Negocios unipersonales", "Patrimonio neto total",
                new HerenciaCampo("TipoId", "Tipo ID"), new HerenciaCampo("NumeroId", "Número ID"), new HerenciaCampo("Nombres", "Razón social / nombres"),
                new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País")),
            new HerenciaTabla("332", "Bienes inmuebles", "Avalúo comercial",
                new HerenciaCampo("Tipo", "Tipo inmueble"), new HerenciaCampo("Predio", "Clave catastral / número predio"), new HerenciaCampo("Ubicacion", "Ubicación"),
                new HerenciaCampo("Pais", "País"), new HerenciaCampo("Provincia", "Provincia"), new HerenciaCampo("Canton", "Cantón")),
            new HerenciaTabla("333", "Vehículos", "Total avalúos comerciales",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"),
                new HerenciaCampo("Identificacion", "Placa / RAMV / CPN / identificación exterior")),
            new HerenciaTabla("334", "Dinero en efectivo y acreencias", "Valor total",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"),
                new HerenciaCampo("Identificacion", "RUC / identificación exterior"), new HerenciaCampo("Institucion", "Razón social institución financiera"), new HerenciaCampo("Documento", "Número cuenta / documento")),
            new HerenciaTabla("335", "Derechos representativos de capital", "Valor total",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"),
                new HerenciaCampo("Identificacion", "RUC / identificación exterior"), new HerenciaCampo("Institucion", "Razón social / institución"), new HerenciaCampo("Cantidad", "Número de derechos", "integer")),
            new HerenciaTabla("336", "Otros muebles y derechos", "Avalúo comercial total",
                new HerenciaCampo("Tipo", "Tipo"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País"), new HerenciaCampo("Cantidad", "Cantidad", "integer")),
            new HerenciaTabla("431", "Gastos no cubiertos por seguros", "Base imponible",
                new HerenciaCampo("Tipo", "Tipo gasto"), new HerenciaCampo("Ruc", "RUC"), new HerenciaCampo("Emisor", "Razón social emisor"), new HerenciaCampo("Comprobantes", "Número comprobantes", "integer")),
            new HerenciaTabla("432", "Deudas hereditarias", "Monto total pagado",
                new HerenciaCampo("Tipo", "Tipo deuda"), new HerenciaCampo("TipoId", "Tipo ID"), new HerenciaCampo("NumeroId", "Número ID"),
                new HerenciaCampo("Acreedor", "Razón social / nombres acreedor"), new HerenciaCampo("Ubicacion", "Ubicación"), new HerenciaCampo("Pais", "País")),
            new HerenciaTabla("EX", "Otras exoneraciones por leyes especiales", "Valor exoneración",
                new HerenciaCampo("BaseLegal", "Base legal"), new HerenciaCampo("Articulos", "Número de artículos"), new HerenciaCampo("RegistroOficial", "Número de Registro Oficial"), new HerenciaCampo("FechaPublicacion", "Fecha de publicación", "date"))
        };

        static HerenciaStore()
        {
            foreach (var campo in CamposDatos)
            {
                string clave = campo.Nombre == "TipoId" ? "A" : campo.Nombre == "TipoIdRepresentante" ? "D" :
                    campo.Nombre == "Parentesco" ? "B" : campo.Nombre == "EstadoCivil" ? "E" : null;
                if (clave != null) campo.Opciones = Catalogos[clave];
            }
            var tipos = new Dictionary<string, string> { { "332", "G" }, { "333", "H" }, { "334", "I" }, { "335", "J" }, { "336", "K" }, { "431", "L" }, { "432", "M" } };
            foreach (var tabla in Tablas)
            {
                if (tabla.Codigo.StartsWith("3"))
                    tabla.Campos = new[] { new HerenciaCampo("Donante", "Donante", "text", "DONACION") }.Concat(tabla.Campos).ToArray();
                if (tabla.Codigo == "332")
                    tabla.Campos = tabla.Campos.Concat(new[] { new HerenciaCampo("CondicionDonacion", "Condición de la donación", "text", "DONACION") {
                        Opciones = new[] { "Sin reservas", "Nuda propiedad", "Derecho de usufructo" } } }).ToArray();
                foreach (var campo in tabla.Campos)
                {
                    string clave;
                    if (campo.Nombre == "TipoId" && tabla.Codigo != "DON") campo.Opciones = Catalogos["D"];
                    if (campo.Nombre == "Ubicacion") campo.Opciones = Catalogos["F"];
                    if (campo.Nombre == "Tipo" && tipos.TryGetValue(tabla.Codigo, out clave))
                    { campo.Opciones = Catalogos[clave]; campo.Multiple = true; }
                }
            }
        }

        public static JavaScriptSerializer Serializador()
        { return new JavaScriptSerializer { MaxJsonLength = 2000000, RecursionLimit = 32 }; }

        public static bool EsHerencia(int idServicio, string descripcion = null)
        {
            string desc = (descripcion ?? "").Trim().ToUpperInvariant().Replace("Ó", "O");
            return idServicio == 56 || desc == "DECLARACION DE HERENCIAS" || desc == "DECLARACION DE HERENCIA";
        }

        public static string Valor(Dictionary<string, string> datos, string clave)
        { string valor; return datos != null && datos.TryGetValue(clave, out valor) ? (valor ?? "").Trim() : ""; }

        public static bool Visible(HerenciaCampo campo, HerenciaDocumento doc)
        {
            if (campo.Condicion == "") return true;
            if (campo.Condicion == "HERENCIA") return doc.Modalidad == "HERENCIA";
            if (campo.Condicion == "DONACION") return doc.Modalidad == "DONACION";
            if (campo.Condicion == "ACEPTACION") return doc.Modalidad == "HERENCIA" &&
                (Valor(doc.Datos, "FechaDefuncion") == "" || string.CompareOrdinal(Valor(doc.Datos, "FechaDefuncion"), "2016-07-21") >= 0);
            if (campo.Condicion == "HIJO") return doc.Modalidad == "HERENCIA" && Valor(doc.Datos, "Parentesco") == "Hijo";
            if (campo.Condicion == "CONYUGE_HISTORICO") return doc.Modalidad == "HERENCIA" && Valor(doc.Datos, "Parentesco") == "Cónyuge" &&
                string.CompareOrdinal(FechaHecho(doc), "2021-11-29") >= 0 && string.CompareOrdinal(FechaHecho(doc), "2023-01-11") < 0;
            if (campo.Condicion == "SUSTITUTIVA") return Valor(doc.Datos, "TipoDeclaracion") == "SUSTITUTIVA";
            if (campo.Condicion == "Representante") return Valor(doc.Datos, "MantieneRepresentante") == "SI" &&
                Valor(doc.Datos, "Representante") != "" && Valor(doc.Datos, "Representante") != "NINGUNO";
            if (campo.Condicion == "PresuncionDonacion") return doc.Modalidad == "DONACION" && Valor(doc.Datos, "PresuncionDonacion") == "SI";
            if (campo.Condicion == "Discapacidad" && doc.Modalidad != "HERENCIA") return false;
            if ((campo.Condicion == "Testamento" || campo.Condicion == "SucesionIndivisa") && doc.Modalidad != "HERENCIA") return false;
            return Valor(doc.Datos, campo.Condicion) == "SI";
        }

        public static string FechaHecho(HerenciaDocumento doc)
        {
            if (doc.Modalidad == "DONACION") return Valor(doc.Datos, "FechaDonacion");
            string defuncion = Valor(doc.Datos, "FechaDefuncion");
            return defuncion != "" && string.CompareOrdinal(defuncion, "2016-07-21") < 0 ? defuncion : Valor(doc.Datos, "FechaAceptacion");
        }

        public static decimal Redondear(decimal valor) { return Math.Round(valor, 2, MidpointRounding.AwayFromZero); }
        private static decimal Monto(HerenciaDocumento doc, string clave)
        { string valor = Valor(doc.Datos, clave); return valor == "" ? 0m : decimal.Parse(valor, CultureInfo.InvariantCulture); }

        public static void AdaptarFlujo(HerenciaDocumento doc)
        {
            if (doc.VersionFlujo >= 2) return;
            doc.Datos = doc.Datos ?? new Dictionary<string, string>();
            doc.Tablas = doc.Tablas ?? new Dictionary<string, List<HerenciaFila>>();
            doc.PasoActual = doc.PasoActual <= 1 ? 1 : doc.PasoActual <= 5 ? 3 : doc.PasoActual == 6 ? 4 : 5;
            doc.Datos["InformarValores"] = "SI";
            doc.Datos["TipoDeclaracion"] = Valor(doc.Datos, "TipoDeclaracion") == "" ? "ORIGINAL" : doc.Datos["TipoDeclaracion"];
            doc.Datos["MantieneRepresentante"] = Valor(doc.Datos, "Representante") != "" && Valor(doc.Datos, "Representante") != "NINGUNO" ? "SI" : "NO";
            if (doc.Modalidad == "DONACION" && Valor(doc.Datos, "NumeroId") != "" && !doc.Tablas.ContainsKey("DON"))
            {
                // Conservar el donante único de los documentos del wizard anterior; completar su detalle al revisar.
                doc.Tablas["DON"] = new List<HerenciaFila> { new HerenciaFila { Campos = new Dictionary<string, string> {
                    { "TipoId", Valor(doc.Datos, "TipoId") }, { "NumeroId", Valor(doc.Datos, "NumeroId") },
                    { "Nombres", Valor(doc.Datos, "Nombres") }, { "FechaEscritura", Valor(doc.Datos, "FechaDonacion") } } } };
                foreach (var tabla in doc.Tablas.Where(t => t.Key.StartsWith("3")))
                    foreach (var fila in tabla.Value) fila.Campos["Donante"] = Valor(doc.Datos, "NumeroId");
            }
            doc.VersionFlujo = 2;
        }

        public static void ValidarEtapa(HerenciaDocumento doc, int etapa)
        {
            if (etapa >= 1)
            {
                foreach (string nombre in new[] { "FechaDefuncion", "FechaAceptacion", "FechaDonacion" })
                {
                    var campo = CamposDatos.First(c => c.Nombre == nombre);
                    if (Visible(campo, doc)) ValidarCampo(campo, doc.Datos, true);
                }
                if (doc.Modalidad == "HERENCIA" && Visible(CamposDatos.First(c => c.Nombre == "FechaAceptacion"), doc) &&
                    string.CompareOrdinal(Valor(doc.Datos, "FechaAceptacion"), Valor(doc.Datos, "FechaDefuncion")) < 0)
                    throw new InvalidOperationException("La aceptación no puede ser anterior al fallecimiento.");
            }
            if (etapa >= 2)
            {
                foreach (string nombre in new[] { "InformarValores", "Parentesco", "Discapacidad", "Testamento", "TotalHerederos", "MantieneRepresentante", "BienesExterior", "SucesionIndivisa" })
                {
                    var campo = CamposDatos.First(c => c.Nombre == nombre);
                    if (Visible(campo, doc)) ValidarCampo(campo, doc.Datos, true);
                }
                if (Valor(doc.Datos, "InformarValores") != "SI") throw new InvalidOperationException("Este formulario requiere informar valores, como la opción habilitada en SRI.");
                if (doc.Modalidad == "HERENCIA" && Monto(doc, "TotalHerederos") < 1m) throw new InvalidOperationException("Debe existir al menos un heredero / legatario.");
            }
            if (etapa >= 3)
            {
                foreach (string nombre in new[] { "TipoId", "NumeroId", "Nombres", "EstadoCivil", "PorcentajeDiscapacidad", "FechaTestamento", "Representante", "TipoIdRepresentante", "NumeroIdRepresentante", "NombresRepresentante", "RucSucesion", "DenominacionSucesion", "HijoMenor", "ConyugeSinHijos", "PresuncionDonacion" })
                {
                    var campo = CamposDatos.First(c => c.Nombre == nombre);
                    if (Visible(campo, doc)) ValidarCampo(campo, doc.Datos, true);
                }
                if (Valor(doc.Datos, "MantieneRepresentante") == "SI" && Valor(doc.Datos, "Representante") == "NINGUNO")
                    throw new InvalidOperationException("Seleccione Tutor, Curador o Apoderado.");
                if (doc.Modalidad == "DONACION" && doc.Tablas["DON"].Count == 0) throw new InvalidOperationException("Registre al menos un donante.");
                foreach (var tabla in Tablas.Where(t => (t.Codigo != "DON" || doc.Modalidad == "DONACION") && (!t.Codigo.StartsWith("4") || doc.Modalidad == "HERENCIA")))
                    foreach (var fila in doc.Tablas[tabla.Codigo]) ValidarFila(doc, tabla, fila, true);
                if (Monto(doc, "CreditoExterior732") > 0m && Valor(doc.Datos, "LimiteCreditoExterior") == "")
                    throw new InvalidOperationException("Registre el límite del crédito exterior verificado en SRI.");
                if (!doc.ImpuestoCalculado.HasValue) throw new InvalidOperationException(doc.AvisoCalculo);
                if (Monto(doc, "LimiteCreditoExterior") > doc.ImpuestoCausado.Value) throw new InvalidOperationException("El límite exterior no puede superar el impuesto causado.");
                if (Monto(doc, "Imputacion898") > doc.ImpuestoPagar.Value) throw new InvalidOperationException("La imputación al impuesto no puede superar el impuesto a pagar.");
                if (Monto(doc, "Imputacion897") + Monto(doc, "Imputacion898") + Monto(doc, "Imputacion899") > Monto(doc, "PagoPrevio890"))
                    throw new InvalidOperationException("La imputación total no puede superar el pago previo.");
            }
        }

        public static bool CampoFilaVisible(HerenciaCampo campo, HerenciaDocumento doc, Dictionary<string, string> campos)
        {
            if (campo.Condicion == "DONACION" && doc.Modalidad != "DONACION") return false;
            string ubicacion = Valor(campos, "Ubicacion").ToLowerInvariant();
            bool esExterior = ubicacion.IndexOf("exterior") >= 0;
            if (campo.Nombre == "Pais") return esExterior;
            if (campo.Nombre == "Provincia" || campo.Nombre == "Canton") return !esExterior;
            if (campo.Nombre == "PaisNotaria") return Valor(campos, "UbicacionNotaria").IndexOf("exterior", StringComparison.OrdinalIgnoreCase) >= 0;
            if (campo.Nombre == "CantonNotaria") return Valor(campos, "UbicacionNotaria").IndexOf("ecuador", StringComparison.OrdinalIgnoreCase) >= 0;
            if (campo.Nombre == "NumeroNotaria") return Valor(campos, "UbicacionNotaria") != "No aplica";
            return true;
        }

        private static void ValidarFila(HerenciaDocumento doc, HerenciaTabla tabla, HerenciaFila fila, bool requerido)
        {
            foreach (var campo in tabla.Campos)
                if (CampoFilaVisible(campo, doc, fila.Campos)) ValidarCampo(campo, fila.Campos, requerido);
            if (Valor(fila.Campos, "Ubicacion") == "Exterior" && Valor(doc.Datos, "BienesExterior") != "SI")
                throw new InvalidOperationException("Habilite bienes o derechos del exterior en Preguntas para registrar esta ubicación.");
            if (tabla.Codigo.StartsWith("3") && doc.Modalidad == "DONACION" &&
                (requerido || Valor(fila.Campos, "Donante") != "") &&
                !doc.Tablas["DON"].Any(d => Valor(d.Campos, "NumeroId") == Valor(fila.Campos, "Donante")))
                throw new InvalidOperationException("Seleccione un donante registrado para cada bien.");
            if (tabla.Codigo == "DON" && Valor(fila.Campos, "FechaEscritura") != "" &&
                Valor(fila.Campos, "FechaEscritura") != Valor(doc.Datos, "FechaDonacion"))
                throw new InvalidOperationException("La fecha del donante debe corresponder al período / acto de esta declaración.");
            if (tabla.Codigo == "DON" && Valor(fila.Campos, "NumeroId") != "" &&
                !Valor(fila.Campos, "NumeroId").All(char.IsLetterOrDigit)) throw new InvalidOperationException("La identificación del donante no admite espacios ni caracteres especiales.");
        }

        private static void ValidarCampo(HerenciaCampo campo, Dictionary<string, string> datos, bool requerido)
        {
            string valor = Valor(datos, campo.Nombre);
            if (campo.Nombre == "Ubicacion" && !string.IsNullOrEmpty(valor))
            {
                if (valor.Equals("EN EL ECUADOR", StringComparison.OrdinalIgnoreCase) || valor.Equals("ECUADOR", StringComparison.OrdinalIgnoreCase))
                    valor = datos[campo.Nombre] = "Ecuador";
                else if (valor.Equals("EN EL EXTERIOR", StringComparison.OrdinalIgnoreCase) || valor.Equals("EXTERIOR", StringComparison.OrdinalIgnoreCase))
                    valor = datos[campo.Nombre] = "Exterior";
            }
            if (campo.Nombre == "CondicionDonacion" && (valor.Equals("SELECCIONE", StringComparison.OrdinalIgnoreCase) || valor == ""))
            {
                valor = datos[campo.Nombre] = "Sin reservas";
            }
            if (valor.Length > 500) throw new InvalidOperationException(campo.Etiqueta + ": máximo 500 caracteres.");
            if (valor == "") { if (requerido) throw new InvalidOperationException("Complete " + campo.Etiqueta + "."); return; }
            // Compatibilidad con identificaciones y países de los borradores existentes.
            if (campo.Opciones != null && campo.Opciones.Contains("ID tributaria del exterior"))
            {
                if (valor == "Cedula") valor = "Cédula";
                if (valor == "Identificacion del exterior" || valor == "Identificación del exterior") valor = "ID tributaria del exterior";
            }
            // Residencia antes era texto libre; conservar los valores guardados al validar.
            if (campo.Opciones != null && campo.Nombre != "PaisResidencia")
            {
                // Se conservan las opciones individuales guardadas; solo los tipos admiten una lista.
                string[] seleccion = new[] { valor };
                if (campo.Multiple && valor.StartsWith("[", StringComparison.Ordinal))
                {
                    try
                    {
                        var lista = Serializador().DeserializeObject(valor) as object[];
                        seleccion = lista != null && lista.All(opcion => opcion is string) ? lista.Cast<string>().ToArray() : null;
                    }
                    catch (ArgumentException) { throw new InvalidOperationException(campo.Etiqueta + ": opciones inválidas."); }
                    catch (InvalidOperationException) { throw new InvalidOperationException(campo.Etiqueta + ": opciones inválidas."); }
                }
                if (seleccion == null || seleccion.Length == 0 || seleccion.Length > campo.Opciones.Length ||
                    seleccion.Distinct().Count() != seleccion.Length || seleccion.Any(opcion => !campo.Opciones.Contains(opcion)))
                    throw new InvalidOperationException(campo.Etiqueta + ": opción inválida.");
            }
            DateTime fecha; decimal numero;
            if (campo.Tipo == "date")
            {
                string[] dateFormats = new[] { "yyyy-MM-dd", "dd/MM/yyyy", "yyyy/MM/dd", "d/M/yyyy" };
                if (!DateTime.TryParseExact(valor, dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha) &&
                    !DateTime.TryParse(valor, CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
                {
                    throw new InvalidOperationException(campo.Etiqueta + ": ingrese una fecha válida que no sea futura.");
                }
                if (fecha > DateTime.Today.AddDays(1))
                {
                    throw new InvalidOperationException(campo.Etiqueta + ": ingrese una fecha válida que no sea futura.");
                }
                datos[campo.Nombre] = fecha.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            }
            if (campo.Tipo == "percent" || campo.Tipo == "integer" || campo.Tipo == "money")
            {
                if (!decimal.TryParse(valor, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out numero) || numero < 0 || numero > 999999999999m ||
                    (campo.Tipo == "percent" && numero > 100) || (campo.Tipo == "integer" && numero != decimal.Truncate(numero)))
                    throw new InvalidOperationException(campo.Etiqueta + ": valor numérico inválido.");
            }
            if (campo.Tipo == "sino" && valor != "SI" && valor != "NO") throw new InvalidOperationException(campo.Etiqueta + ": seleccione Sí o No.");
            if (campo.Tipo == "representante" && !new[] { "NINGUNO", "TUTOR", "CURADOR", "APODERADO" }.Contains(valor))
                throw new InvalidOperationException("Representante inválido.");
        }

        public static void RecalcularYValidar(HerenciaDocumento doc, bool finalizar)
        {
            if (doc == null || doc.Datos == null || doc.Tablas == null) throw new InvalidOperationException("Información incompleta.");
            AdaptarFlujo(doc);
            if (doc.PasoActual < 1 || doc.PasoActual > 5) throw new InvalidOperationException("Paso de declaración inválido.");
            if (doc.Modalidad != "HERENCIA" && doc.Modalidad != "DONACION") throw new InvalidOperationException("Seleccione Herencia o Donación.");
            foreach (var campo in CamposDatos)
            {
                if (!Visible(campo, doc)) { doc.Datos.Remove(campo.Nombre); continue; }
                ValidarCampo(campo, doc.Datos, false);
            }
            doc.Datos["PrimerGrado"] = doc.Modalidad == "HERENCIA" && new[] { "Hijo", "Padre", "Madre" }.Contains(Valor(doc.Datos, "Parentesco")) ? "SI" : "NO";
            if (Valor(doc.Datos, "Discapacidad") == "SI" && Valor(doc.Datos, "PorcentajeDiscapacidad") != "" && decimal.Parse(Valor(doc.Datos, "PorcentajeDiscapacidad"), CultureInfo.InvariantCulture) == 0)
                throw new InvalidOperationException("El porcentaje de discapacidad debe ser mayor a cero.");
            string ruc = Valor(doc.Datos, "RucSucesion");
            if (ruc != "" && (ruc.Length != 13 || !ruc.All(char.IsDigit))) throw new InvalidOperationException("El RUC de sucesión indivisa debe contener 13 dígitos.");
            doc.Totales = new Dictionary<string, decimal>();
            if (doc.Tablas.Keys.Any(k => !Tablas.Any(t => t.Codigo == k))) throw new InvalidOperationException("Tabla de herencias desconocida.");
            if (!doc.Tablas.ContainsKey("DON")) doc.Tablas["DON"] = new List<HerenciaFila>();
            foreach (var tabla in Tablas)
            {
                List<HerenciaFila> filas;
                if (!doc.Tablas.TryGetValue(tabla.Codigo, out filas)) filas = new List<HerenciaFila>();
                if (filas == null || filas.Count > 1000) throw new InvalidOperationException("Cantidad de filas inválida en " + tabla.Codigo + ".");
                foreach (var fila in filas)
                {
                    if (fila == null || fila.Campos == null) throw new InvalidOperationException("Fila incompleta en " + tabla.Codigo + ".");
                    bool activa = tabla.Codigo == "DON" ? doc.Modalidad == "DONACION" :
                        !tabla.Codigo.StartsWith("4") || doc.Modalidad == "HERENCIA";
                    if (activa) ValidarFila(doc, tabla, fila, finalizar);
                    if (fila.ValorTotal < 0 || fila.ValorTotal > 999999999999m || fila.Cuota < 0 || fila.Cuota > 100)
                        throw new InvalidOperationException("Monto o porcentaje inválido en " + tabla.Codigo + ".");
                    string condicion = tabla.Codigo == "332" && doc.Modalidad == "DONACION" ? Valor(fila.Campos, "CondicionDonacion") : "";
                    decimal factor = condicion == "Nuda propiedad" ? .4m : condicion == "Derecho de usufructo" ? .6m : 1m;
                    fila.Porcion = tabla.Codigo == "DON" ? 0m : Redondear(tabla.Codigo == "EX" ? fila.ValorTotal : fila.ValorTotal * fila.Cuota / 100m * factor);
                    if (tabla.Codigo == "EX") fila.Cuota = 100m;
                }
                doc.Tablas[tabla.Codigo] = filas;
                doc.Totales[tabla.Codigo] = (tabla.Codigo.StartsWith("4") && doc.Modalidad != "HERENCIA") ? 0m : filas.Sum(f => f.Porcion);
                if (tabla.Codigo.StartsWith("3"))
                {
                    int codigo = int.Parse(tabla.Codigo, CultureInfo.InvariantCulture);
                    doc.Totales[(codigo - 20).ToString()] = filas.Sum(f => Valor(f.Campos, "Cantidad") == "" ? 1m : decimal.Parse(Valor(f.Campos, "Cantidad"), CultureInfo.InvariantCulture));
                    doc.Totales[(codigo - 10).ToString()] = filas.Sum(f => Redondear(f.ValorTotal));
                }
            }
            if (doc.Modalidad == "DONACION")
            {
                var donantes = doc.Tablas["DON"];
                if (donantes.Select(d => Valor(d.Campos, "NumeroId")).Where(id => id != "").GroupBy(id => id).Any(g => g.Count() > 1))
                    throw new InvalidOperationException("No registre dos veces la misma identificación de donante.");
                doc.Totales["298"] = donantes.Count(d => string.Equals(Valor(d.Campos, "PaisResidencia").Trim(), "Ecuador", StringComparison.OrdinalIgnoreCase));
                doc.Totales["299"] = donantes.Count(d => Valor(d.Campos, "PaisResidencia").Trim() != "" && !string.Equals(Valor(d.Campos, "PaisResidencia").Trim(), "Ecuador", StringComparison.OrdinalIgnoreCase));
            }
            doc.Totales["411"] = doc.Modalidad == "HERENCIA" ? doc.Tablas["431"].Sum(f => Valor(f.Campos, "Comprobantes") == "" ? 0m : decimal.Parse(Valor(f.Campos, "Comprobantes"), CultureInfo.InvariantCulture)) : 0m;
            doc.Totales["421"] = doc.Modalidad == "HERENCIA" ? doc.Tablas["431"].Sum(f => Redondear(f.ValorTotal)) : 0m;
            doc.Totales["422"] = doc.Modalidad == "HERENCIA" ? doc.Tablas["432"].Sum(f => Redondear(f.ValorTotal)) : 0m;
            decimal ingresos = Tablas.Where(t => t.Codigo.StartsWith("3")).Sum(t => doc.Totales[t.Codigo]);
            decimal deducibles = doc.Modalidad == "HERENCIA" ? (doc.Totales["431"] + doc.Totales["432"]) : 0m;
            doc.Totales["399"] = doc.Totales["Ingresos"] = ingresos; doc.Totales["499"] = doc.Totales["Deducibles"] = deducibles;
            // La exoneración de primer grado estuvo vigente 29/11/2021–10/01/2023.
            // LRTI art.36(d), sentencia 110-21-IN/22: desde 11/01/2023 vuelve la reducción de tarifa.
            string fechaHecho = FechaHecho(doc);
            bool historica = doc.Modalidad == "HERENCIA" && string.CompareOrdinal(fechaHecho, "2021-11-29") >= 0 && string.CompareOrdinal(fechaHecho, "2023-01-11") < 0;
            decimal exHistorica = historica && (Valor(doc.Datos, "PrimerGrado") == "SI" || Valor(doc.Datos, "ConyugeSinHijos") == "SI") ? Math.Max(0m, ingresos - deducibles - doc.Totales["EX"]) : 0m;
            doc.Totales["534"] = doc.Totales["EX"];
            doc.Totales["536"] = historica && Valor(doc.Datos, "PrimerGrado") == "SI" ? exHistorica : 0m;
            doc.Totales["537"] = historica && Valor(doc.Datos, "ConyugeSinHijos") == "SI" ? exHistorica : 0m;
            doc.Totales["599"] = doc.Totales["EX"] + exHistorica;
            doc.Totales["631"] = doc.BaseGravada = Math.Max(0m, ingresos - deducibles - doc.Totales["599"]);
            doc.ImpuestoCalculado = null; doc.Reduccion = null; doc.ImpuestoCausado = null;
            doc.ImpuestoPagar = null; doc.TotalPagar = null; doc.EjercicioFiscal = null;
            doc.AvisoCalculo = doc.Modalidad == "HERENCIA"
                ? "Complete las fechas del hecho generador en Período para determinar el ejercicio tributario."
                : "Ingrese la fecha de donación para determinar el ejercicio tributario.";
            if (fechaHecho != "")
            {
                int anio = DateTime.ParseExact(fechaHecho, "yyyy-MM-dd", CultureInfo.InvariantCulture).Year;
                doc.EjercicioFiscal = anio;
                string aviso;
                doc.ImpuestoCalculado = CalcularImpuesto(anio, doc.BaseGravada, out aviso);
                doc.AvisoCalculo = aviso;
                if (doc.ImpuestoCalculado.HasValue)
                {
                    decimal impuesto = doc.ImpuestoCalculado.Value;
                    bool hijo = doc.Modalidad == "HERENCIA" && Valor(doc.Datos, "Parentesco") == "Hijo";
                    decimal grado = Monto(doc, "PorcentajeDiscapacidad");
                    decimal beneficio = hijo && Valor(doc.Datos, "Discapacidad") == "SI" && grado >= 30m ?
                        (grado >= 85m ? 1m : grado >= 75m ? .8m : grado >= 50m ? .7m : .6m) : 0m;
                    doc.Totales["633"] = hijo && Valor(doc.Datos, "HijoMenor") == "SI" ? impuesto : 0m;
                    doc.Totales["634"] = doc.Totales["633"] > 0m ? 0m : Redondear(impuesto * beneficio);
                    doc.Totales["635"] = Valor(doc.Datos, "PrimerGrado") == "SI" && !historica ? Redondear((impuesto - doc.Totales["633"] - doc.Totales["634"]) / 2m) : 0m;
                    doc.Reduccion = doc.Totales["633"] + doc.Totales["634"] + doc.Totales["635"];
                    doc.ImpuestoCausado = doc.ImpuestoCalculado.Value - doc.Reduccion.Value;
                    doc.Totales["632"] = impuesto; doc.Totales["699"] = doc.ImpuestoCausado.Value;
                    doc.Totales["731"] = doc.Modalidad == "DONACION" ? Redondear(Monto(doc, "Retenciones731")) : 0m;
                    doc.Totales["732"] = Valor(doc.Datos, "BienesExterior") == "SI" ? Redondear(Math.Min(Monto(doc, "CreditoExterior732"), Math.Min(Monto(doc, "LimiteCreditoExterior"), doc.ImpuestoCausado.Value))) : 0m;
                    doc.Totales["733"] = doc.Modalidad == "DONACION" && Valor(doc.Datos, "PresuncionDonacion") == "SI" ? Redondear(Monto(doc, "Municipal733")) : 0m;
                    doc.ImpuestoPagar = Math.Max(0m, doc.ImpuestoCausado.Value - doc.Totales["731"] - doc.Totales["732"] - doc.Totales["733"]);
                    doc.Totales["799"] = doc.ImpuestoPagar.Value;
                    doc.Totales["902"] = Math.Max(0m, doc.ImpuestoPagar.Value - Monto(doc, "Imputacion898"));
                    doc.TotalPagar = Redondear(doc.Totales["902"] + Monto(doc, "Interes903") + Monto(doc, "Multa904"));
                    doc.Totales["TotalFinal"] = doc.TotalPagar.Value;
                }
            }
            if (finalizar) ValidarEtapa(doc, 3);
            if (!doc.DeclaradoSri && !string.IsNullOrWhiteSpace(doc.FechaSri) && !string.IsNullOrWhiteSpace(doc.ComprobanteSri))
            {
                doc.DeclaradoSri = true;
            }
            bool requerirSri = finalizar && doc.DeclaradoSri;
            if (doc.DeclaradoSri)
            {
                var datosSri = new Dictionary<string, string> { { "FechaSri", doc.FechaSri ?? "" }, { "ComprobanteSri", doc.ComprobanteSri ?? "" } };
                if (requerirSri || !string.IsNullOrWhiteSpace(doc.FechaSri))
                    ValidarCampo(new HerenciaCampo("FechaSri", "Fecha de declaración SRI", "date"), datosSri, requerirSri);
                if (requerirSri || !string.IsNullOrWhiteSpace(doc.ComprobanteSri))
                    ValidarCampo(new HerenciaCampo("ComprobanteSri", "Número de declaración / comprobante SRI"), datosSri, requerirSri);
                doc.FechaSri = datosSri["FechaSri"];
                doc.ComprobanteSri = datosSri["ComprobanteSri"];
            }
            else { doc.FechaSri = ""; doc.ComprobanteSri = ""; }
            if (finalizar && !doc.DeclaradoSri) throw new InvalidOperationException("El caso permanece abierto hasta registrar la declaración realizada en el SRI.");
        }

        private static SqlConnection Conexion()
        {
            var config = ConfigurationManager.ConnectionStrings["DB_9AE444_facturacionAvConnectionString"];
            if (config == null) throw new InvalidOperationException("No se encontró la conexión del sistema.");
            return new SqlConnection(config.ConnectionString);
        }

        private static string Error(Exception ex)
        {
            var sql = ex as SqlException;
            if (sql != null && sql.Number == 208) return "No existe dbo.GTHERENCIADETALLE. Ejecute manualmente GTHERENCIADETALLE.sql antes de guardar avance.";
            return "No fue posible acceder a la información de Herencias. Revise la conexión y la estructura de GTHERENCIADETALLE.";
        }

        public static bool Cargar(int idClienteServicio, out HerenciaDocumento doc, out string error)
        {
            doc = null; error = "";
            try
            {
                using (var cn = Conexion())
                using (var cmd = new SqlCommand("SELECT DatosJson FROM dbo.GTHERENCIADETALLE WHERE IdClienteServicio=@id", cn))
                {
                    cmd.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                    cn.Open(); var json = cmd.ExecuteScalar();
                    if (json != null && json != DBNull.Value) { doc = Serializador().Deserialize<HerenciaDocumento>((string)json); AdaptarFlujo(doc); }
                    return true;
                }
            }
            catch (Exception ex) { error = Error(ex); return false; }
        }

        public static bool PuedeFinalizar(int idClienteServicio, out string error)
        {
            HerenciaDocumento doc;
            if (!Cargar(idClienteServicio, out doc, out error)) return false;
            try
            {
                RecalcularYValidar(doc, true); return true;
            }
            catch (Exception ex) { error = ex.Message; return false; }
        }

        public static bool Guardar(int idClienteServicio, int idUsuario, HerenciaDocumento doc, out string error)
        {
            error = "";
            try
            {
                RecalcularYValidar(doc, false);
                using (var cn = Conexion())
                {
                    cn.Open();
                    using (var tx = cn.BeginTransaction(IsolationLevel.Serializable))
                    using (var cmd = new SqlCommand(@"
UPDATE dbo.GTHERENCIADETALLE WITH (UPDLOCK, HOLDLOCK)
SET DatosJson=@json, DeclaradoSri=@declarado, FechaDeclaracionSri=@fecha,
    ComprobanteSri=@comprobante, IdUsuario=@usuario, FechaModificacion=GETDATE()
WHERE IdClienteServicio=@id;
IF @@ROWCOUNT=0
    INSERT INTO dbo.GTHERENCIADETALLE
    (IdClienteServicio,DatosJson,DeclaradoSri,FechaDeclaracionSri,ComprobanteSri,IdUsuario)
    VALUES (@id,@json,@declarado,@fecha,@comprobante,@usuario);", cn, tx))
                    {
                        cmd.Parameters.Add("@id", SqlDbType.Int).Value = idClienteServicio;
                        cmd.Parameters.Add("@usuario", SqlDbType.Int).Value = idUsuario;
                        cmd.Parameters.Add("@json", SqlDbType.NVarChar, -1).Value = Serializador().Serialize(doc);
                        cmd.Parameters.Add("@declarado", SqlDbType.Bit).Value = doc.DeclaradoSri;
                        DateTime parsedFecha;
                        object sqlFecha = DBNull.Value;
                        if (doc.DeclaradoSri && !string.IsNullOrWhiteSpace(doc.FechaSri))
                        {
                            if (DateTime.TryParseExact(doc.FechaSri, new[] { "yyyy-MM-dd", "dd/MM/yyyy", "yyyy/MM/dd" }, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedFecha) ||
                                DateTime.TryParse(doc.FechaSri, CultureInfo.InvariantCulture, DateTimeStyles.None, out parsedFecha))
                            {
                                sqlFecha = parsedFecha.Date;
                            }
                        }
                        cmd.Parameters.Add("@fecha", SqlDbType.Date).Value = sqlFecha;
                        cmd.Parameters.Add("@comprobante", SqlDbType.NVarChar, 500).Value = doc.ComprobanteSri ?? "";
                        cmd.ExecuteNonQuery(); Cliente360ActividadService.RegistrarVenta(tx.Connection, tx, idClienteServicio, idUsuario, "Declaración de herencia guardada"); tx.Commit(); return true;
                    }
                }
            }
            catch (InvalidOperationException ex) { error = ex.Message; return false; }
            catch (Exception ex) { error = Error(ex); return false; }
        }
    }
}
