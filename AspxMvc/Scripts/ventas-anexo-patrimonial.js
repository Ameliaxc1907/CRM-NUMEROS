(function (window, document) {
    "use strict";

    var categoryTitles = {
        A: "Dinero e Inversiones",
        B: "Capital",
        C: "Ctas. por Cobrar",
        D: "Bienes Muebles",
        E: "Vehículos",
        F: "Derechos",
        G: "Inmuebles",
        H: "Otros Activos",
        I: "Deudas y Pasivos",
        J: "Patrimonio y Declaración DIMM"
    };

    function field(key, label, type, options, required, full) {
        return { key: key, label: label, type: type || "text", options: options || [], required: required !== false, full: !!full };
    }

    var yesNo = ["No", "Sí"];
    var location = ["Ecuador", "Exterior"];
    var locationDinero = ["ECU - EN EL ECUADOR", "EXT - EN EL EXTERIOR"];
    var countries = ["Ecuador", "Colombia", "Perú", "Chile", "Argentina", "Estados Unidos", "España", "Otro"];
    var countriesExterior = [
        "COLOMBIA",
        "PERÚ",
        "ESTADOS UNIDOS",
        "ESPAÑA",
        "CHILE",
        "ARGENTINA",
        "PANAMÁ",
        "MÉXICO",
        "ALEMANIA",
        "BRASIL",
        "CANADÁ",
        "ITALIA",
        "SUIZA",
        "URUGUAY",
        "VENEZUELA",
        "BOLIVIA",
        "COSTA RICA",
        "FRANCIA",
        "REINO UNIDO",
        "AUSTRALIA",
        "AUSTRIA",
        "BÉLGICA",
        "CUBA",
        "DINAMARCA",
        "EL SALVADOR",
        "GUATEMALA",
        "HONDURAS",
        "NICARAGUA",
        "PARAGUAY",
        "PORTUGAL",
        "REPÚBLICA DOMINICANA",
        "ISLAS CAIMÁN",
        "BAHAMAS",
        "OTRO PAÍS"
    ];
    var ifisEcuadorList = [
        "BANCO PICHINCHA C.A.",
        "BANCO DE GUAYAQUIL S.A.",
        "BANCO DEL PACIFICO S.A.",
        "PRODUBANCO S.A.",
        "BANCO BOLIVARIANO C.A.",
        "BANCO INTERNACIONAL S.A.",
        "BANCO DEL AUSTRO S.A.",
        "BANCO SOLIDARIO S.A.",
        "BANCO GENERAL RUMIÑAHUI S.A.",
        "BANCO PROCREDIT S.A.",
        "BANCO DE LOJA S.A.",
        "BANCO DE MACHALA S.A.",
        "BANCO DINERS CLUB DEL ECUADOR S.A.",
        "BANCO VISIONFUND ECUADOR S.A.",
        "BANCO CAPITAL S.A.",
        "BANCO D-MIRO S.A.",
        "BANCO FINCA S.A.",
        "BANCO DELBANK S.A.",
        "BANCO COOPNACIONAL S.A.",
        "BANCODESARROLLO (BANCO DE DESARROLLO DE LOS PUEBLOS S.A.)",
        "BANCO AMAZONAS S.A.",
        "BANCO CITIBANK N.A.",
        "BANECUADOR B.P.",
        "BANCO DE DESARROLLO DEL ECUADOR B.P. (BDE)",
        "CORPORACION FINANCIERA NACIONAL B.P. (CFN)",
        "BIESS - BANCO DEL INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL",
        "MUTUALISTA PICHINCHA",
        "MUTUALISTA AZUAY",
        "MUTUALISTA IMBABURA",
        "COAC JUVENTUD ECUATORIANA PROGRESISTA (JEP)",
        "COAC POLICIA NACIONAL LTDA.",
        "COAC 29 DE OCTUBRE LTDA.",
        "COAC JARDIN AZUAYO",
        "COAC ALIANZA DEL VALLE",
        "COAC PABLO MUÑOZ VEGA",
        "COAC OSCUS LTDA.",
        "COAC ANDALUCIA LTDA.",
        "COAC TULCAN LTDA.",
        "COAC RIOBAMBA LTDA.",
        "COAC SAN FRANCISCO LTDA.",
        "COAC 15 DE ABRIL LTDA.",
        "COAC SANTA ROSA LTDA.",
        "COAC ATUNTAQUI LTDA.",
        "COAC CACPECO LTDA.",
        "COAC CACPE PASTAZA LTDA.",
        "COAC CACPE BIBLIAN LTDA.",
        "COAC CACPE GUALACEO LTDA.",
        "COAC COOPROGRESO LTDA.",
        "COAC PADRE JULIAN LORENTE",
        "COAC 23 DE JULIO LTDA.",
        "COAC MANANTIAL DE ORO",
        "COAC GUARANDA LTDA.",
        "COAC AMBATO LTDA.",
        "COAC CHIBULEO",
        "COAC LUCHA CAMPESINA",
        "COAC KULLKI WASI",
        "COAC MUSHUC RUNA LTDA.",
        "COAC 9 DE OCTUBRE LTDA.",
        "COAC 4 DE OCTUBRE LTDA.",
        "COAC COTOCOLLAO LTDA.",
        "COAC COMERCIO LTDA.",
        "COAC EL SAGRARIO LTDA.",
        "COAC DAULE LTDA.",
        "OTRA INSTITUCION FINANCIERA DEL ECUADOR"
    ];
    var identityTypes = ["Cédula", "RUC", "Pasaporte", "Identificación del exterior"];

    var ecuadorProvincias = [
        { code: "01", name: "AZUAY" },
        { code: "02", name: "BOLIVAR" },
        { code: "03", name: "CAÑAR" },
        { code: "04", name: "CARCHI" },
        { code: "05", name: "COTOPAXI" },
        { code: "06", name: "CHIMBORAZO" },
        { code: "07", name: "EL ORO" },
        { code: "08", name: "ESMERALDAS" },
        { code: "09", name: "GUAYAS" },
        { code: "10", name: "IMBABURA" },
        { code: "11", name: "LOJA" },
        { code: "12", name: "LOS RIOS" },
        { code: "13", name: "MANABI" },
        { code: "14", name: "MORONA SANTIAGO" },
        { code: "15", name: "NAPO" },
        { code: "16", name: "PASTAZA" },
        { code: "17", name: "PICHINCHA" },
        { code: "18", name: "TUNGURAHUA" },
        { code: "19", name: "ZAMORA CHINCHIPE" },
        { code: "20", name: "GALAPAGOS" },
        { code: "21", name: "SUCUMBIOS" },
        { code: "22", name: "ORELLANA" },
        { code: "23", name: "SANTO DOMINGO DE LOS TSACHILAS" },
        { code: "24", name: "SANTA ELENA" }
    ];

    var ecuadorCantonesPorProvincia = {
        "AZUAY": ["CUENCA", "CAMILO PONCE ENRIQUEZ", "CHORDELEG", "EL PAN", "GIRON", "GUACHAPALA", "GUALACEO", "NABON", "OÑA", "PAUTE", "PUCARA", "SAN FERNANDO", "SANTA ISABEL", "SEVILLA DE ORO", "SIGSIG"],
        "BOLIVAR": ["GUARANDA", "CALUMA", "CHILLANES", "CHIMBO", "ECHEANDIA", "LAS NAVES", "SAN MIGUEL"],
        "CAÑAR": ["AZOGUES", "BIBLIAN", "CAÑAR", "DELEG", "EL TAMBO", "LA TRONCAL", "SUSCAL"],
        "CARCHI": ["TULCAN", "BOLIVAR", "ESPEJO", "MIRA", "MONTUFAR", "SAN PEDRO DE HUACA"],
        "COTOPAXI": ["LATACUNGA", "LA MANA", "PANGUA", "PUJILI", "SALCEDO", "SAQUISILI", "SIGCHOS"],
        "CHIMBORAZO": ["RIOBAMBA", "ALAUSI", "COLTA", "CHAMBO", "CHUNCHI", "CUMANDA", "GUAMOTE", "GUANO", "PALLATANGA", "PENIPE"],
        "EL ORO": ["MACHALA", "ARENILLAS", "ATAHUALPA", "BALSAS", "CHILLA", "EL GUABO", "HUAQUILLAS", "LAS LAJAS", "MARCABELI", "PASAJE", "PIÑAS", "PORTOVELO", "SANTA ROSA", "ZARUMA"],
        "ESMERALDAS": ["ESMERALDAS", "ATACAMES", "ELOY ALFARO", "MUISNE", "QUININDE", "RIOVERDE", "SAN LORENZO"],
        "GALAPAGOS": ["SAN CRISTOBAL", "ISABELA", "SANTA CRUZ"],
        "GUAYAS": ["GUAYAQUIL", "ALFREDO BAQUERIZO MORENO (JUJAN)", "BALAO", "BALZAR", "COLIMES", "DAULE", "DURAN", "EL EMPALME", "EL TRIUNFO", "GENERAL ANTONIO ELIZALDE (BUCAY)", "ISIDRO AYORA", "LOMAS DE SARGENTILLO", "MARCELINO MARIDUEÑA", "MILAGRO", "NARANJAL", "NARANJITO", "NOBOL", "PALESTINA", "PEDRO CARBO", "PLAYAS (GENERAL VILLAMIL)", "SALITRE (URBINA JADO)", "SAMBORONDON", "SANTA LUCIA", "SIMON BOLIVAR", "YAGUACHI"],
        "IMBABURA": ["IBARRA", "ANTONIO ANTE", "COTACACHI", "OTAVALO", "PIMAMPIRO", "SAN MIGUEL DE URCUQUI"],
        "LOJA": ["LOJA", "CALVAS", "CATAMAYO", "CELICA", "CHAGUARPAMBA", "ESPINDOLA", "GONZANAMA", "MACARA", "OLMEDO", "PALTAS", "PINDAL", "PUYANGO", "QUILANGA", "SARAGURO", "SOZORANGA", "ZAPOTILLO"],
        "LOS RIOS": ["BABAHOYO", "BABA", "BUENA FE", "MOCACHE", "MONTALVO", "PALENQUE", "PUEBLOVIEJO", "QUEVEDO", "QUINSALOMA", "URDANETA", "VALENCIA", "VENTANAS", "VINCES"],
        "MANABI": ["PORTOVIEJO", "24 DE MAYO", "BOLIVAR", "CHONE", "EL CARMEN", "FLAVIO ALFARO", "JAMA", "JARAMIJO", "JIPIJAPA", "JUNIN", "MANTA", "MONTECRISTI", "OLMEDO", "PAJAN", "PEDERNALES", "PICHINCHA", "PUERTO LOPEZ", "ROCAFUERTE", "SAN VICENTE", "SANTA ANA", "SUCRE", "TOSAGUA"],
        "MORONA SANTIAGO": ["MORONA", "GUALAQUIZA", "HUAMBOYA", "LIMON INDANZA", "LOGROÑO", "PABLO SEXTO", "PALORA", "SAN JUAN BOSCO", "SANTIAGO", "SUCUA", "TAISHA", "TIWINTZA"],
        "NAPO": ["TENA", "ARCHIDONA", "CARLOS JULIO AROSEMENA TOLA", "EL CHACO", "QUIJOS"],
        "ORELLANA": ["FRANCISCO DE ORELLANA", "AGUARICO", "LA JOYA DE LOS SACHAS", "LORETO"],
        "PASTAZA": ["PASTAZA", "ARAJUNO", "MERA", "SANTA CLARA"],
        "PICHINCHA": ["QUITO", "CAYAMBE", "MEJIA", "PEDRO MONCAYO", "PEDRO VICENTE MALDONADO", "PUERTO QUITO", "RUMIÑAHUI", "SAN MIGUEL DE LOS BANCOS"],
        "SANTA ELENA": ["SANTA ELENA", "LA LIBERTAD", "SALINAS"],
        "SANTO DOMINGO DE LOS TSACHILAS": ["SANTO DOMINGO", "LA CONCORDIA"],
        "SUCUMBIOS": ["LAGO AGRIO", "CASCALES", "CUYABENO", "GONZALO PIZARRO", "PUTUMAYO", "SHUSHUFINDI", "SUCUMBIOS"],
        "TUNGURAHUA": ["AMBATO", "BAÑOS DE AGUA SANTA", "CEVALLOS", "MOCHA", "PATATE", "QUERO", "PELILEO", "PILLARO", "TISALEO"],
        "ZAMORA CHINCHIPE": ["ZAMORA", "CENTINELA DEL CONDOR", "CHINCHIPE", "EL PANGUI", "NANGARITZA", "PALANDA", "PAQUISHA", "YACUAMBI", "YANTZAZA"]
    };

    var countryCodes = {
        "Ecuador": "593",
        "ECUADOR": "593",
        "Colombia": "105",
        "COLOMBIA": "105",
        "Perú": "110",
        "PERÚ": "110",
        "PERU": "110",
        "Chile": "102",
        "CHILE": "102",
        "Argentina": "103",
        "ARGENTINA": "103",
        "Estados Unidos": "382",
        "ESTADOS UNIDOS": "382",
        "España": "108",
        "ESPAÑA": "108",
        "ESPANA": "108",
        "Panamá": "126",
        "PANAMÁ": "126",
        "PANAMA": "126",
        "México": "124",
        "MÉXICO": "124",
        "MEXICO": "124",
        "Alemania": "101",
        "ALEMANIA": "101",
        "Brasil": "107",
        "BRASIL": "107",
        "Bolivia": "106",
        "BOLIVIA": "106",
        "Canadá": "108",
        "CANADA": "108",
        "Costa Rica": "112",
        "COSTA RICA": "112",
        "Francia": "119",
        "FRANCIA": "119",
        "Italia": "122",
        "ITALIA": "122",
        "Reino Unido": "130",
        "REINO UNIDO": "130",
        "Suiza": "131",
        "SUIZA": "131",
        "Uruguay": "132",
        "URUGUAY": "132",
        "Venezuela": "133",
        "VENEZUELA": "133",
        "Otro": "534",
        "OTRO": "534",
        "OTRO PAÍS": "534"
    };

    var schemas = {
        A: {
            title: "Dinero e inversiones en instituciones financieras",
            fields: [
                field("tipoIngreso", "Dinero en:", "select", ["EFE - EFECTIVO", "IFI - INSTITUCIONES FINANCIERAS", "OTR - OTROS DEPOSITARIOS"]),
                field("tipo", "Tipo", "select", ["EFECTIVO", "INVERSIONES FINANCIERAS", "CUENTA DE AHORROS", "CUENTA CORRIENTE"]),
                field("ubicacion", "Ubicación del dinero", "select", locationDinero),
                field("pais", "País", "select", []),
                field("nombreInstitucion", "Nombre de la institución financiera en el Ecuador", "select", ifisEcuadorList, false),
                field("moneda", "Tipo de moneda", "select", ["USD", "EUR", "Otra"]),
                field("saldo", "Saldo (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoIngreso", "Dinero en"], ["tipo", "Tipo"], ["ubicacion", "Ubicación"], ["pais", "País"], ["nombreInstitucion", "Institución"], ["saldo", "Saldo"]]
        },
        B: {
            title: "Derechos representativos de capital",
            fields: [
                field("tipoInversion", "Tipo de inversión", "select", ["Acciones o participaciones en sociedades", "Fondos de inversión", "Fideicomisos", "Fondos complementarios o previsionales cerrados", "Sociedades sin fines de lucro"]),
                field("ubicacion", "Ubicación de la inversión", "select", locationDinero),
                field("pais", "País", "select", []),
                field("nombreEntidad", "Sociedad, fondo, fideicomiso u otro"),
                field("porcentaje", "Porcentaje de participación", "number", [], false),
                field("numeroAcciones", "Número de acciones o participaciones", "number", [], false),
                field("valor", "Valor de la inversión (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoInversion", "Tipo"], ["ubicacion", "Ubicación"], ["pais", "País"], ["nombreEntidad", "Entidad"], ["porcentaje", "Participación"], ["valor", "Valor"]]
        },
        C: {
            title: "Cuentas por cobrar",
            fields: [
                field("tipoDeudor", "Tipo de deudor", "select", ["Persona natural", "Persona jurídica"]),
                field("tipoIdentificacion", "Tipo de identificación", "select", identityTypes),
                field("identificacion", "Número de identificación"),
                field("nombreDeudor", "Nombre del deudor"),
                field("ubicacion", "Ubicación de la cuenta por cobrar", "select", location),
                field("pais", "País", "select", countries),
                field("saldo", "Saldo (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoDeudor", "Tipo"], ["identificacion", "Identificación"], ["nombreDeudor", "Deudor"], ["pais", "País"], ["saldo", "Saldo"]]
        },
        D: {
            title: "Bienes muebles y construcciones en curso",
            fields: [
                field("tipoBien", "Tipo de bien", "select", ["Maquinaria y equipo", "Inventario de mercaderías", "Activo biológico, incluye semovientes", "Muebles, enseres y otros", "Plantas productoras", "Construcciones en curso"]),
                field("ubicacion", "Ubicación de los bienes", "select", locationDinero),
                field("pais", "País", "select", []),
                field("valor", "Valor (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoBien", "Tipo de bien"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        E: {
            title: "Vehículos motorizados terrestres, naves y aeronaves",
            fields: [
                field("tipoVehiculo", "Tipo de vehículo", "select", ["Vehículo motorizado terrestre", "Nave", "Aeronave"]),
                field("registro", "Registro, matrícula, placa o chasis"),
                field("descripcion", "Marca, modelo o descripción", "text", [], false),
                field("ubicacion", "Ubicación del vehículo", "select", locationDinero),
                field("pais", "País", "select", []),
                field("valor", "Valor del vehículo (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoVehiculo", "Tipo"], ["registro", "Registro"], ["descripcion", "Descripción"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        F: {
            title: "Derechos",
            fields: [
                field("tipoDerecho", "Tipo de derecho", "select", ["Usufructo", "Uso", "Habitación", "Propiedad intelectual", "Plusvalía o goodwill", "Marcas y patentes", "Derechos en acuerdos de concesión", "Otros"]),
                field("ubicacion", "Ubicación del derecho", "select", locationDinero),
                field("pais", "País", "select", []),
                field("valor", "Valor (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoDerecho", "Tipo de derecho"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        G: {
            title: "Bienes inmuebles",
            fields: [
                field("tipoInmueble", "Tipo de inmueble", "select", ["Casa", "Departamento", "Terreno", "Oficina", "Local comercial", "Almacenera o bodega", "Propiedad rural", "Otro"]),
                field("claveCatastral", "Clave catastral"),
                field("fechaInscripcion", "Fecha de inscripción", "date"),
                field("ubicacion", "Ubicación del inmueble", "select", locationDinero),
                field("pais", "País", "select", []),
                field("provincia", "Provincia", "select", []),
                field("canton", "Cantón", "select", []),
                field("valor", "Valor del inmueble (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["tipoInmueble", "Tipo"], ["claveCatastral", "Clave catastral"], ["ubicacion", "Ubicación"], ["provincia", "Provincia"], ["canton", "Cantón"], ["valor", "Valor"]]
        },
        H: {
            title: "Otros activos",
            fields: [
                field("descripcion", "Descripción"),
                field("ubicacion", "Ubicación del activo", "select", locationDinero),
                field("pais", "País", "select", []),
                field("valor", "Valor (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["descripcion", "Descripción"], ["ubicacion", "Ubicación"], ["pais", "País"], ["valor", "Valor"]]
        },
        I: {
            title: "Deudas y pasivos",
            fields: [
                field("tipoAcreedor", "Tipo de acreedor", "select", [
                    "IFI - INSTITUCIONES FINANCIERAS",
                    "CRE - CREDITO A MUTUO",
                    "IES - IESS / BIESS",
                    "OTR - OTROS"
                ]),
                field("tipoIdentificacion", "Tipo de identificación", "select", []),
                field("identificacion", "Número de identificación"),
                field("nombreAcreedor", "Nombre del acreedor"),
                field("domicilio", "Domicilio del acreedor", "select", locationDinero),
                field("pais", "País del acreedor", "select", []),
                field("registroBancoCentral", "Número de registro en Banco Central", "text", [], false),
                field("saldo", "Saldo de la deuda (USD)", "number"),
                field("parteRelacionada", "Parte relacionada", "select", yesNo),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [
                ["tipoAcreedor", "Tipo acreedor"],
                ["identificacion", "Identificación"],
                ["nombreAcreedor", "Acreedor"],
                ["domicilio", "Domicilio"],
                ["pais", "País"],
                ["saldo", "Saldo (USD)"],
                ["parteRelacionada", "Parte rel."]
            ]
        },
        J: {
            title: "Patrimonio del año anterior",
            fields: [
                field("patrimonioAnterior", "Patrimonio del ejercicio anterior (USD)", "number"),
                field("observaciones", "Observaciones", "textarea", [], false, true)
            ],
            grid: [["patrimonioAnterior", "Patrimonio anterior"], ["observaciones", "Observaciones"]]
        }
    };

    function escapeHtml(value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;").replace(/'/g, "&#39;");
    }

    function escapeXml(value) {
        return String(value == null ? "" : value)
            .replace(/&/g, "&amp;").replace(/</g, "&lt;").replace(/>/g, "&gt;")
            .replace(/"/g, "&quot;").replace(/'/g, "&apos;");
    }

    function uid() {
        return "pat-" + Date.now().toString(36) + "-" + Math.random().toString(36).slice(2, 9);
    }

    function parseRecords(hidden) {
        try {
            var parsed = JSON.parse(hidden.value || "[]");
            if (!Array.isArray(parsed)) return [];
            parsed.forEach(function (item) {
                if ((item.valor == null || parseFloat(item.valor) === 0) && item.campos) {
                    var calculated = numericValue(item.campos);
                    if (calculated > 0) {
                        item.valor = calculated;
                    }
                }
            });
            return parsed;
        } catch (ignore) {
            return [];
        }
    }

    function numericValue(fields) {
        if (!fields) return 0;
        var keys = ["saldo", "valor", "patrimonioAnterior"];
        for (var i = 0; i < keys.length; i++) {
            var key = keys[i];
            if (fields[key] !== undefined && fields[key] !== null && String(fields[key]).trim() !== "") {
                var value = parseFloat(String(fields[key]).replace(",", "."));
                if (!isNaN(value)) return value;
            }
        }
        return 0;
    }

    function formatCurrency(value) {
        var number = parseFloat(value || 0);
        return "$ " + (isNaN(number) ? 0 : number).toLocaleString("es-EC", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
    }

    function formatNumber2Dec(value) {
        var number = parseFloat(value || 0);
        if (isNaN(number)) number = 0;
        return number.toFixed(2);
    }

    function summaryFor(category, fields) {
        var candidates = {
            A: ["tipoIngreso", "nombreInstitucion"],
            B: ["tipoInversion", "nombreEntidad"],
            C: ["nombreDeudor", "identificacion"],
            D: ["tipoBien"],
            E: ["descripcion", "tipoVehiculo", "registro"],
            F: ["tipoDerecho"],
            G: ["tipoInmueble", "claveCatastral"],
            H: ["descripcion"],
            I: ["nombreAcreedor", "tipoAcreedor"],
            J: ["patrimonioAnterior"]
        }[category] || [];
        var parts = [];
        for (var i = 0; i < candidates.length; i++) {
            if (fields[candidates[i]]) parts.push(fields[candidates[i]]);
        }
        return parts.join(" · ") || categoryTitles[category];
    }

    function initPanel(panel) {
        if (panel.getAttribute("data-patrimonial-ready") === "1") return;
        panel.setAttribute("data-patrimonial-ready", "1");

        var hidden = panel.querySelector("[id$='hfPatrimonialData']");
        var modal = panel.querySelector(".patrimonial-modal");
        var form = panel.querySelector(".patrimonial-modal-form");
        var modalTitle = panel.querySelector(".patrimonial-modal-title");
        var modalSubtitle = panel.querySelector(".patrimonial-modal-subtitle");
        var gridTitle = panel.querySelector(".patrimonial-grid-title");
        var gridHead = panel.querySelector(".patrimonial-grid thead");
        var gridBody = panel.querySelector(".patrimonial-grid tbody");
        var empty = panel.querySelector(".patrimonial-empty");
        var validationMessage = panel.querySelector(".patrimonial-modal-validation");

        if (!validationMessage) {
            validationMessage = document.createElement("div");
            validationMessage.className = "patrimonial-modal-validation";
            validationMessage.setAttribute("role", "alert");
            validationMessage.hidden = true;
            if (form && form.parentNode) {
                form.parentNode.insertBefore(validationMessage, form);
            }
        }

        // Main tabs state
        var activeMainTab = "activos";
        try {
            activeMainTab = window.sessionStorage.getItem("anexo-patrimonial-maintab") || "activos";
        } catch (e) {
            activeMainTab = "activos";
        }
        if (["activos", "pasivos", "patrimonio"].indexOf(activeMainTab) < 0) activeMainTab = "activos";

        var activeCategory = "A";
        try {
            activeCategory = window.sessionStorage.getItem("anexo-patrimonial-categoria") || "A";
        } catch (storageError) {
            activeCategory = "A";
        }
        if (!schemas[activeCategory] || activeCategory === "I" || activeCategory === "J") activeCategory = "A";

        var editingId = null;
        var records = parseRecords(hidden);

        function persist() {
            hidden.value = JSON.stringify(records);
        }

        function categoryRecords(category) {
            return records.filter(function (item) { return item.categoria === category; });
        }

        function calculateTotals() {
            var sumActivos = 0;
            var activosLetters = ["A", "B", "C", "D", "E", "F", "G", "H"];
            for (var i = 0; i < activosLetters.length; i++) {
                var catList = categoryRecords(activosLetters[i]);
                sumActivos += catList.reduce(function (acc, it) { return acc + (parseFloat(it.valor) || 0); }, 0);
            }

            var pasivosList = categoryRecords("I");
            var sumPasivos = pasivosList.reduce(function (acc, it) { return acc + (parseFloat(it.valor) || 0); }, 0);

            var sumPatrimonio = sumActivos - sumPasivos;

            return {
                activos: sumActivos,
                pasivos: sumPasivos,
                patrimonio: sumPatrimonio,
                totalCreditos: categoryRecords("C").reduce(function (acc, it) { return acc + (parseFloat(it.valor) || 0); }, 0),
                totalDerechos: categoryRecords("F").reduce(function (acc, it) { return acc + (parseFloat(it.valor) || 0); }, 0)
            };
        }

        function getPatrimonioRecord() {
            return records.find(function (item) { return item.categoria === "J"; }) || null;
        }

        function switchMainTab(tabKey) {
            activeMainTab = tabKey;
            try {
                window.sessionStorage.setItem("anexo-patrimonial-maintab", tabKey);
            } catch (e) { }

            var tabButtons = panel.querySelectorAll("[data-patrimonial-main-tab]");
            Array.prototype.forEach.call(tabButtons, function (btn) {
                var current = btn.getAttribute("data-patrimonial-main-tab");
                var active = current === activeMainTab;
                btn.classList.toggle("is-active", active);
                btn.setAttribute("aria-selected", active ? "true" : "false");
            });

            var tabViews = panel.querySelectorAll("[data-tab-view]");
            Array.prototype.forEach.call(tabViews, function (view) {
                view.hidden = view.getAttribute("data-tab-view") !== activeMainTab;
            });

            render();
        }

        function getTaxpayerMetadata() {
            var anio = panel.getAttribute("data-anio-fiscal") || "";
            if (!anio) {
                var anioEl = document.querySelector("[id$='txtAnioInicio']");
                if (anioEl) anio = anioEl.value || (anioEl.options && anioEl.options[anioEl.selectedIndex] ? anioEl.options[anioEl.selectedIndex].text : "");
            }
            if (!anio) anio = String(new Date().getFullYear());

            var ruc = panel.getAttribute("data-cliente-ruc") || "";
            var nombre = panel.getAttribute("data-cliente-nombre") || "";
            var tipoIdent = panel.getAttribute("data-cliente-tipo") || "R";

            if (!nombre) {
                var token = document.querySelector(".racTokenText");
                if (token) nombre = token.textContent.trim();
            }
            return { anio: anio, ruc: ruc, nombre: nombre, tipoIdent: tipoIdent };
        }

        function renderActivos() {
            var totals = calculateTotals();
            var buttons = panel.querySelectorAll("[data-patrimonial-category]");
            Array.prototype.forEach.call(buttons, function (button) {
                var category = button.getAttribute("data-patrimonial-category");
                var list = categoryRecords(category);
                var total = list.reduce(function (sum, item) { return sum + (parseFloat(item.valor) || 0); }, 0);
                button.classList.toggle("is-active", category === activeCategory);
                button.setAttribute("aria-pressed", category === activeCategory ? "true" : "false");
                var count = button.querySelector(".patrimonial-card-count");
                var amount = button.querySelector(".patrimonial-card-amount");
                if (count) count.textContent = list.length + (list.length === 1 ? " registro" : " registros");
                if (amount) amount.textContent = formatCurrency(total);
            });

            // Actualizar tabla oficial de resumen DIMM SRI Activos
            var summaryRows = panel.querySelectorAll(".patrimonial-dimm-summary-table tbody tr[data-cat-row]");
            Array.prototype.forEach.call(summaryRows, function (tr) {
                var cat = tr.getAttribute("data-cat-row");
                var list = categoryRecords(cat);
                var total = list.reduce(function (sum, item) { return sum + (parseFloat(item.valor) || 0); }, 0);
                var countEl = tr.querySelector("[data-summary-count='" + cat + "']");
                var valEl = tr.querySelector("[data-summary-val='" + cat + "']");
                if (countEl) countEl.textContent = list.length;
                if (valEl) valEl.textContent = formatCurrency(total);
                tr.classList.toggle("is-selected", cat === activeCategory);
            });

            var totalActivosTableEl = panel.querySelector("[data-summary-activos-table-val]");
            if (totalActivosTableEl) totalActivosTableEl.textContent = formatCurrency(totals.activos);

            var schema = schemas[activeCategory];
            var list = categoryRecords(activeCategory);
            if (gridTitle) gridTitle.textContent = activeCategory + ". " + schema.title;

            if (gridHead) {
                gridHead.innerHTML = "<tr>" + schema.grid.map(function (column) {
                    return "<th>" + escapeHtml(column[1]) + "</th>";
                }).join("") + "<th class='patrimonial-actions-col'>Acciones</th></tr>";
            }

            if (gridBody) {
                gridBody.innerHTML = list.map(function (item) {
                    return "<tr>" + schema.grid.map(function (column) {
                        var value = item.campos && item.campos[column[0]] != null ? item.campos[column[0]] : "";
                        if (column[0] === "saldo" || column[0] === "valor")
                            value = formatCurrency(value);
                        return "<td data-label='" + escapeHtml(column[1]) + "'>" + escapeHtml(value || "—") + "</td>";
                    }).join("") +
                    "<td class='patrimonial-row-actions'>" +
                        "<button type='button' class='patrimonial-icon-button' data-edit='" + escapeHtml(item.id) + "' aria-label='Editar registro'>✎</button>" +
                        "<button type='button' class='patrimonial-icon-button is-danger' data-delete='" + escapeHtml(item.id) + "' aria-label='Eliminar registro'>×</button>" +
                    "</td></tr>";
                }).join("");
            }

            if (empty) empty.hidden = list.length > 0;
            var wrap = panel.querySelector(".patrimonial-grid-wrap");
            if (wrap) wrap.hidden = list.length === 0;
        }

        function renderPasivos() {
            var list = categoryRecords("I");
            var total = list.reduce(function (sum, item) { return sum + (parseFloat(item.valor) || 0); }, 0);

            var summaryBadge = panel.querySelector("[data-summary-pasivos-val]");
            if (summaryBadge) summaryBadge.textContent = formatCurrency(total);

            var summaryFooter = panel.querySelector("[data-summary-pasivos-footer-val]");
            if (summaryFooter) summaryFooter.textContent = formatCurrency(total);

            var tbody = panel.querySelector(".patrimonial-pasivos-grid tbody");
            if (tbody) {
                tbody.innerHTML = list.map(function (item) {
                    var c = item.campos || {};
                    return "<tr>" +
                        "<td data-label='Tipo acreedor'>" + escapeHtml(c.tipoAcreedor || "—") + "</td>" +
                        "<td data-label='Tipo identificación'>" + escapeHtml(c.tipoIdentificacion || "—") + "</td>" +
                        "<td data-label='Número identificación'>" + escapeHtml(c.identificacion || "—") + "</td>" +
                        "<td data-label='Acreedor'>" + escapeHtml(c.nombreAcreedor || "—") + "</td>" +
                        "<td data-label='Domicilio/País'>" + escapeHtml((c.domicilio || "") + (c.pais ? " · " + c.pais : "")) + "</td>" +
                        "<td data-label='Reg. Banco Central'>" + escapeHtml(c.registroBancoCentral || "—") + "</td>" +
                        "<td data-label='Saldo' class='patrimonial-num-cell'>" + formatCurrency(c.saldo || item.valor) + "</td>" +
                        "<td data-label='Parte rel.'>" + escapeHtml(c.parteRelacionada || "No") + "</td>" +
                        "<td class='patrimonial-row-actions'>" +
                            "<button type='button' class='patrimonial-icon-button' data-edit-pasivo='" + escapeHtml(item.id) + "' aria-label='Editar pasivo'>✎</button>" +
                            "<button type='button' class='patrimonial-icon-button is-danger' data-delete='" + escapeHtml(item.id) + "' aria-label='Eliminar pasivo'>×</button>" +
                        "</td>" +
                    "</tr>";
                }).join("");
            }

            var pasivosEmpty = panel.querySelector(".patrimonial-pasivos-empty");
            if (pasivosEmpty) pasivosEmpty.hidden = list.length > 0;
            var pasivosWrap = panel.querySelector(".patrimonial-pasivos-grid-wrap");
            if (pasivosWrap) pasivosWrap.hidden = list.length === 0;
        }

        function updateConyugalCardVisibility() {
            var divTopTipoDec = document.getElementById("divPatrimonialTipoDecCol");
            if (divTopTipoDec) {
                divTopTipoDec.style.display = "flex";
                var periodBox = divTopTipoDec.closest(".service-period-panel") || divTopTipoDec.closest(".period-box");
                if (periodBox) {
                    periodBox.classList.add("patrimonial-period-panel");
                }
            }

            var elTopTipoDec = document.getElementById("patTopXmlTipoDec");
            var tipoDec = elTopTipoDec ? elTopTipoDec.value : "IND";
            var card = document.getElementById("divPatrimonialConyugalCard");
            if (card) {
                card.style.display = (tipoDec === "CON") ? "block" : "none";
            }

            var elPoseeSi = document.getElementById("patPoseeConyugeSi");
            var poseeSi = !elPoseeSi || elPoseeSi.checked;
            var campos = document.getElementById("divPatrimonialConyugeCampos");
            if (campos) {
                campos.style.display = poseeSi ? "block" : "none";
            }
        }

        function renderPatrimonio() {
            var totals = calculateTotals();

            // Bloque 1: Cálculo del patrimonio actual
            var elActivo = panel.querySelector("#patCalcTotalActivo");
            var elPasivo = panel.querySelector("#patCalcTotalPasivo");
            var elPatrimonio = panel.querySelector("#patCalcTotalPatrimonio");
            if (elActivo) elActivo.value = formatCurrency(totals.activos);
            if (elPasivo) elPasivo.value = formatCurrency(totals.pasivos);
            if (elPatrimonio) elPatrimonio.value = formatCurrency(totals.patrimonio);

            // Cargar datos guardados en Cat J si no están en inputs
            var recJ = getPatrimonioRecord();
            var jCampos = (recJ && recJ.campos) ? recJ.campos : {};

            var elHijos = panel.querySelector("#patAtribuibleHijos");
            var elConyugal = panel.querySelector("#patSociedadConyugal");
            var elIndividual = panel.querySelector("#patIndividual");
            var elAnioAnt = panel.querySelector("#patAnioAnterior");
            var elJustific = panel.querySelector("#patJustificVariacion");

            // Solo poblar si el input no tiene foco activo
            if (document.activeElement !== elHijos && elHijos && jCampos.atribuibleHijos != null) elHijos.value = jCampos.atribuibleHijos;
            if (document.activeElement !== elConyugal && elConyugal && jCampos.sociedadConyugal != null) elConyugal.value = jCampos.sociedadConyugal;
            if (document.activeElement !== elIndividual && elIndividual) {
                if (jCampos.individual != null) elIndividual.value = jCampos.individual;
                else if (!elIndividual.value || elIndividual.value === "0.00") elIndividual.value = formatNumber2Dec(totals.patrimonio);
            }
            if (document.activeElement !== elAnioAnt && elAnioAnt && jCampos.anioAnterior != null) elAnioAnt.value = jCampos.anioAnterior;
            if (document.activeElement !== elJustific && elJustific && jCampos.justificVariacion != null) elJustific.value = jCampos.justificVariacion;

            // Bloque 4: Datos de identificación de la declaración SRI DIMM (autodetectados)
            var meta = getTaxpayerMetadata();
            var finalAnio = jCampos.xmlAnio || meta.anio;
            var finalNum = jCampos.xmlNumIdent || meta.ruc;
            var finalNom = jCampos.xmlNombre || meta.nombre;
            var finalTipo = jCampos.xmlTipoIdent || meta.tipoIdent || "R";

            var elXmlAnio = panel.querySelector("#patXmlAnio");
            var elXmlTipoDec = panel.querySelector("#patXmlTipoDec");
            var elXmlTipoIdent = panel.querySelector("#patXmlTipoIdent");
            var elXmlNumIdent = panel.querySelector("#patXmlNumIdent");
            var elXmlNombre = panel.querySelector("#patXmlNombre");
            var elXmlReg = panel.querySelector("#patXmlRegularizacion");

            if (elXmlAnio) elXmlAnio.value = finalAnio;
            if (elXmlNumIdent) elXmlNumIdent.value = finalNum;
            if (elXmlNombre) elXmlNombre.value = finalNom;
            if (elXmlTipoIdent) elXmlTipoIdent.value = finalTipo;
            if (elXmlReg && !elXmlReg.value) elXmlReg.value = "2";

            var prevAnio = panel.querySelector("#patXmlPreviewAnio");
            var prevTipo = panel.querySelector("#patXmlPreviewTipoIdent");
            var prevNum = panel.querySelector("#patXmlPreviewNumIdent");
            var prevNom = panel.querySelector("#patXmlPreviewNombre");

            if (prevAnio) prevAnio.textContent = finalAnio || "—";
            if (prevTipo) {
                var tipoTxt = "RUC";
                var tU = String(finalTipo).toUpperCase();
                if (tU === "C" || tU.indexOf("CED") >= 0) tipoTxt = "Cédula";
                else if (tU === "P" || tU.indexOf("PAS") >= 0) tipoTxt = "Pasaporte";
                prevTipo.textContent = tipoTxt;
            }
            if (prevNum) prevNum.textContent = finalNum || "(Detectado desde cliente)";
            if (prevNom) prevNom.textContent = finalNom || "(Detectado desde cliente)";

            var elTopTipoDec = document.getElementById("patTopXmlTipoDec");
            var currentTipoDec = jCampos.xmlTipoDec || (elTopTipoDec ? elTopTipoDec.value : "IND");
            if (!jCampos.xmlTipoDec) {
                var valConyugal = parseFloat(jCampos.sociedadConyugal || 0) || 0;
                if (valConyugal > 0) currentTipoDec = "CON";
            }
            if (elTopTipoDec && document.activeElement !== elTopTipoDec) elTopTipoDec.value = currentTipoDec;
            if (elXmlTipoDec) elXmlTipoDec.value = currentTipoDec;

            var prevTipoDec = panel.querySelector("#patXmlPreviewTipoDec");
            if (prevTipoDec) {
                if (currentTipoDec === "CON") prevTipoDec.textContent = "Sociedad conyugal o unión de hecho";
                else if (currentTipoDec === "SOC") prevTipoDec.textContent = "Sociedad";
                else prevTipoDec.textContent = "Individual";
            }

            var elPoseeSi = document.getElementById("patPoseeConyugeSi");
            var elPoseeNo = document.getElementById("patPoseeConyugeNo");
            var poseeConyugeVal = jCampos.xmlPoseeConyuge || "SI";
            if (elPoseeSi && elPoseeNo) {
                if (poseeConyugeVal === "NO") elPoseeNo.checked = true;
                else elPoseeSi.checked = true;
            }

            var elConyugeTipo = document.getElementById("patConyugeTipoIdent");
            var elConyugeNum = document.getElementById("patConyugeNumIdent");
            var elConyugeNom = document.getElementById("patConyugeNombre");

            if (elConyugeTipo && document.activeElement !== elConyugeTipo && jCampos.xmlTipoIdentConyuge) {
                elConyugeTipo.value = jCampos.xmlTipoIdentConyuge;
            }
            if (elConyugeNum && document.activeElement !== elConyugeNum && jCampos.xmlNumIdentConyuge != null) {
                elConyugeNum.value = jCampos.xmlNumIdentConyuge;
            }
            if (elConyugeNom && document.activeElement !== elConyugeNom && jCampos.xmlNombreConyuge != null) {
                elConyugeNom.value = jCampos.xmlNombreConyuge;
            }

            // Sincronizar campos ocultos de conyuge
            var hPosee = panel.querySelector("#patXmlPoseeConyuge");
            var hTipoC = panel.querySelector("#patXmlTipoIdentConyuge");
            var hNumC = panel.querySelector("#patXmlNumIdentConyuge");
            var hNomC = panel.querySelector("#patXmlNombreConyuge");
            if (hPosee) hPosee.value = poseeConyugeVal;
            if (hTipoC) hTipoC.value = (elConyugeTipo ? elConyugeTipo.value : (jCampos.xmlTipoIdentConyuge || "C"));
            if (hNumC) hNumC.value = (elConyugeNum ? elConyugeNum.value : (jCampos.xmlNumIdentConyuge || ""));
            if (hNomC) hNomC.value = (elConyugeNom ? elConyugeNom.value : (jCampos.xmlNombreConyuge || ""));

            // Tab 3 vista previa de conyuge
            var previewConyugeRow = panel.querySelector("#divPatXmlPreviewConyugeRow");
            var previewConyugeVal = panel.querySelector("#patXmlPreviewConyuge");
            if (previewConyugeRow && previewConyugeVal) {
                if (currentTipoDec === "CON") {
                    previewConyugeRow.style.display = "block";
                    if (poseeConyugeVal === "NO") {
                        previewConyugeVal.textContent = "No posee cónyuge o conviviente";
                    } else {
                        var cNum = elConyugeNum ? elConyugeNum.value : (jCampos.xmlNumIdentConyuge || "");
                        var cNom = elConyugeNom ? elConyugeNom.value : (jCampos.xmlNombreConyuge || "");
                        var cTipo = elConyugeTipo ? elConyugeTipo.value : (jCampos.xmlTipoIdentConyuge || "C");
                        var cTipoTxt = cTipo === "R" ? "RUC" : (cTipo === "P" ? "Pasaporte" : "Cédula");
                        if (cNum || cNom) {
                            previewConyugeVal.textContent = cTipoTxt + " " + (cNum || "—") + " · " + (cNom || "—");
                        } else {
                            previewConyugeVal.textContent = "Pendiente de ingresar en encabezado fiscal";
                        }
                    }
                } else {
                    previewConyugeRow.style.display = "none";
                }
            }

            updateConyugalCardVisibility();

            // Bloque 3: Variaciones
            var elVarActual = panel.querySelector("#patVarActual");
            var elVarCrec = panel.querySelector("#patVarCrecimiento");
            var elVarDecr = panel.querySelector("#patVarDecrecimiento");
            var valAnterior = parseFloat((elAnioAnt ? elAnioAnt.value : "0") || 0) || 0;

            if (elVarActual) elVarActual.value = formatCurrency(totals.patrimonio);

            var boxJustific = panel.querySelector("#boxJustificVariacion");
            if (totals.patrimonio > valAnterior) {
                var crec = totals.patrimonio - valAnterior;
                if (elVarCrec) elVarCrec.value = formatCurrency(crec);
                if (elVarDecr) elVarDecr.value = "$ 0,00";
                if (boxJustific) boxJustific.style.display = "";
            } else if (totals.patrimonio < valAnterior) {
                var decr = valAnterior - totals.patrimonio;
                if (elVarCrec) elVarCrec.value = "$ 0,00";
                if (elVarDecr) elVarDecr.value = formatCurrency(decr);
                if (boxJustific) boxJustific.style.display = "none";
            } else {
                if (elVarCrec) elVarCrec.value = "$ 0,00";
                if (elVarDecr) elVarDecr.value = "$ 0,00";
                if (boxJustific) boxJustific.style.display = "none";
            }

            // Validar cuadre de distribución
            var valHijos = parseFloat((elHijos ? elHijos.value : "0") || 0) || 0;
            var valConyugal = parseFloat((elConyugal ? elConyugal.value : "0") || 0) || 0;
            var valIndividual = parseFloat((elIndividual ? elIndividual.value : "0") || 0) || 0;
            var sumaDistribucion = valHijos + valConyugal + valIndividual;
            var diff = Math.abs(sumaDistribucion - totals.patrimonio);

            var alertBox = panel.querySelector("#patrimonialBalanceAlert");
            if (alertBox) {
                if (diff > 0.01) {
                    alertBox.hidden = false;
                    alertBox.className = "patrimonial-balance-alert is-warning";
                    alertBox.innerHTML = "<strong>Descuadre en distribución:</strong> La suma de Hijos (" + formatCurrency(valHijos) + ") + Sociedad Conyugal (" + formatCurrency(valConyugal) + ") + Individual (" + formatCurrency(valIndividual) + ") es " + formatCurrency(sumaDistribucion) + ", pero el Total Patrimonio es " + formatCurrency(totals.patrimonio) + ". Diferencia: <strong>" + formatCurrency(totals.patrimonio - sumaDistribucion) + "</strong>. Use “Auto-cuadrar” para igualar.";
                } else {
                    alertBox.hidden = false;
                    alertBox.className = "patrimonial-balance-alert is-ok";
                    alertBox.innerHTML = "✓ Distribución patrimonial cuadrada correctamente con el Total Declarado (" + formatCurrency(totals.patrimonio) + ").";
                }
            }
        }

        function renderBadges() {
            var totals = calculateTotals();
            var badgeActivos = panel.querySelector("[data-summary='activos']");
            var badgePasivos = panel.querySelector("[data-summary='pasivos']");
            var badgePatrimonio = panel.querySelector("[data-summary='patrimonio']");

            if (badgeActivos) badgeActivos.textContent = formatCurrency(totals.activos);
            if (badgePasivos) badgePasivos.textContent = formatCurrency(totals.pasivos);
            if (badgePatrimonio) badgePatrimonio.textContent = formatCurrency(totals.patrimonio);
        }

        function render() {
            renderBadges();
            if (activeMainTab === "activos") renderActivos();
            else if (activeMainTab === "pasivos") renderPasivos();
            else if (activeMainTab === "patrimonio") renderPatrimonio();
        }

        function savePatrimonioDataFromInputs(triggerServerRecalc) {
            var totals = calculateTotals();
            var elHijos = panel.querySelector("#patAtribuibleHijos");
            var elConyugal = panel.querySelector("#patSociedadConyugal");
            var elIndividual = panel.querySelector("#patIndividual");
            var elAnioAnt = panel.querySelector("#patAnioAnterior");
            var elJustific = panel.querySelector("#patJustificVariacion");

            var meta = getTaxpayerMetadata();
            var elXmlAnio = panel.querySelector("#patXmlAnio");
            var elXmlTipoIdent = panel.querySelector("#patXmlTipoIdent");
            var elXmlNumIdent = panel.querySelector("#patXmlNumIdent");
            var elXmlNombre = panel.querySelector("#patXmlNombre");
            var elXmlReg = panel.querySelector("#patXmlRegularizacion");

            var elTopTipoDec = document.getElementById("patTopXmlTipoDec") || panel.querySelector("#patXmlTipoDec");
            var tipoDecVal = elTopTipoDec ? elTopTipoDec.value : "IND";

            var elPoseeSi = document.getElementById("patPoseeConyugeSi");
            var poseeConyugeVal = (elPoseeSi && elPoseeSi.checked) ? "SI" : "NO";

            var elConyugeTipo = document.getElementById("patConyugeTipoIdent");
            var elConyugeNum = document.getElementById("patConyugeNumIdent");
            var elConyugeNom = document.getElementById("patConyugeNombre");

            var cTipoVal = elConyugeTipo ? elConyugeTipo.value : "C";
            var cNumVal = elConyugeNum ? elConyugeNum.value.trim() : "";
            var cNomVal = elConyugeNom ? elConyugeNom.value.trim() : "";

            var values = {
                atribuibleHijos: formatNumber2Dec(elHijos ? elHijos.value : 0),
                sociedadConyugal: formatNumber2Dec(elConyugal ? elConyugal.value : 0),
                individual: formatNumber2Dec(elIndividual ? elIndividual.value : totals.patrimonio),
                anioAnterior: formatNumber2Dec(elAnioAnt ? elAnioAnt.value : 0),
                justificVariacion: elJustific ? elJustific.value : "",
                xmlAnio: (elXmlAnio && elXmlAnio.value.trim()) ? elXmlAnio.value.trim() : meta.anio,
                xmlTipoDec: tipoDecVal,
                xmlPoseeConyuge: (tipoDecVal === "CON") ? poseeConyugeVal : "NO",
                xmlTipoIdentConyuge: cTipoVal,
                xmlNumIdentConyuge: cNumVal,
                xmlNombreConyuge: cNomVal,
                xmlTipoIdent: (elXmlTipoIdent && elXmlTipoIdent.value) ? elXmlTipoIdent.value : meta.tipoIdent,
                xmlNumIdent: (elXmlNumIdent && elXmlNumIdent.value.trim()) ? elXmlNumIdent.value.trim() : meta.ruc,
                xmlNombre: (elXmlNombre && elXmlNombre.value.trim()) ? elXmlNombre.value.trim() : meta.nombre,
                xmlRegularizacion: elXmlReg ? elXmlReg.value : "2"
            };

            var existing = getPatrimonioRecord();
            var valAnterior = parseFloat(values.anioAnterior || 0) || 0;
            var record = {
                id: existing ? existing.id : uid(),
                categoria: "J",
                titulo: categoryTitles.J,
                resumen: "Anterior: " + formatCurrency(valAnterior) + " · Declarado: " + formatCurrency(totals.patrimonio),
                valor: valAnterior,
                campos: values
            };

            records = records.filter(function (item) { return item.categoria !== "J"; });
            records.push(record);
            persist();
            render();

            if (triggerServerRecalc) {
                var recalc = panel.querySelector("[id$='btnPatrimonialRecalcular']");
                if (recalc) {
                    window.setTimeout(function () { recalc.click(); }, 0);
                }
            }
        }

        function autoCuadrarIndividual() {
            var totals = calculateTotals();
            var elHijos = panel.querySelector("#patAtribuibleHijos");
            var elConyugal = panel.querySelector("#patSociedadConyugal");
            var elIndividual = panel.querySelector("#patIndividual");

            var valHijos = parseFloat((elHijos ? elHijos.value : "0") || 0) || 0;
            var valConyugal = parseFloat((elConyugal ? elConyugal.value : "0") || 0) || 0;
            var individual = totals.patrimonio - valHijos - valConyugal;
            if (individual < 0) individual = 0;

            if (elIndividual) {
                elIndividual.value = formatNumber2Dec(individual);
                savePatrimonioDataFromInputs(false);
            }
        }

        function inputHtml(definition, value) {
            var id = "pat-field-" + definition.key;
            var required = definition.required ? " required" : "";
            var full = definition.full ? " patrimonial-field--full" : "";
            var control = "";
            if (definition.type === "select") {
                control = "<select id='" + id + "' name='" + escapeHtml(definition.key) + "'" + required + ">" +
                    "<option value=''>Seleccione</option>" +
                    definition.options.map(function (option) {
                        var isSelected = String(value) === String(option);
                        if (!isSelected && value) {
                            var vU = String(value).toUpperCase();
                            var oU = String(option).toUpperCase();
                            if ((vU === "ECUADOR" && oU.indexOf("ECU") >= 0) ||
                                (vU === "EXTERIOR" && oU.indexOf("EXT") >= 0) ||
                                (vU === "EFECTIVO" && oU.indexOf("EFE") >= 0) ||
                                (vU.indexOf("INSTITUCION") >= 0 && oU.indexOf("IFI") >= 0) ||
                                (vU.indexOf("DEPOSITARIO") >= 0 && oU.indexOf("OTR") >= 0) ||
                                (vU.indexOf("MUTUO") >= 0 && oU.indexOf("CRE") >= 0) ||
                                (vU.indexOf("IESS") >= 0 && oU.indexOf("IES") >= 0) ||
                                (vU.indexOf("OTRO") >= 0 && oU.indexOf("OTR") >= 0)) {
                                isSelected = true;
                            }
                        }
                        return "<option value='" + escapeHtml(option) + "'" + (isSelected ? " selected" : "") + ">" + escapeHtml(option) + "</option>";
                    }).join("") + "</select>";
            } else if (definition.type === "textarea") {
                control = "<textarea id='" + id + "' name='" + escapeHtml(definition.key) + "' rows='3' maxlength='500'" + required + ">" + escapeHtml(value || "") + "</textarea>";
            } else {
                var step = definition.type === "number" ? " step='0.01' min='0' inputmode='decimal'" : "";
                control = "<input id='" + id + "' name='" + escapeHtml(definition.key) + "' type='" + escapeHtml(definition.type) + "' value='" + escapeHtml(value || "") + "' maxlength='250'" + step + required + " />";
            }
            return "<div class='patrimonial-field" + full + "'><label for='" + id + "'>" +
                escapeHtml(definition.label) + (definition.required ? " <span aria-hidden='true'>*</span>" : "") +
                "</label>" + control + "</div>";
        }

        function setValidationMessage(message) {
            if (!validationMessage) return;
            validationMessage.textContent = message || "";
            validationMessage.hidden = !message;
        }

        function modalControls() {
            return form ? form.querySelectorAll("input, select, textarea") : [];
        }

        function validateModal() {
            var firstInvalid = null;
            Array.prototype.forEach.call(modalControls(), function (control) {
                var valid = typeof control.checkValidity !== "function" || control.checkValidity();
                control.classList.toggle("is-invalid", !valid);
                control.setAttribute("aria-invalid", valid ? "false" : "true");
                if (!valid && !firstInvalid) firstInvalid = control;
            });

            if (!firstInvalid) {
                setValidationMessage("");
                return true;
            }

            setValidationMessage("Complete los campos obligatorios marcados con * antes de guardar.");
            firstInvalid.focus();
            if (typeof firstInvalid.reportValidity === "function")
                firstInvalid.reportValidity();
            return false;
        }

        function setupCategoryAHandlers(form, initialValues) {
            var elDineroEn = form.querySelector("#pat-field-tipoIngreso");
            var elTipo = form.querySelector("#pat-field-tipo");
            var elUbicacion = form.querySelector("#pat-field-ubicacion");
            var elPais = form.querySelector("#pat-field-pais");
            var elInst = form.querySelector("#pat-field-nombreInstitucion");
            if (!elDineroEn || !elTipo || !elUbicacion || !elPais || !elInst) return;

            var initVals = initialValues || {};

            function syncTipo(selectedTipo) {
                var dVal = (elDineroEn.value || "").toUpperCase();
                var currentTipo = selectedTipo !== undefined ? selectedTipo : elTipo.value;
                elTipo.innerHTML = "";

                if (dVal.indexOf("EFE") >= 0 || dVal.indexOf("EFECTIVO") >= 0) {
                    var opt = document.createElement("option");
                    opt.value = "EFECTIVO";
                    opt.textContent = "EFECTIVO";
                    opt.selected = true;
                    elTipo.appendChild(opt);
                } else if (dVal.indexOf("OTR") >= 0 || dVal.indexOf("DEPOSITARIO") >= 0) {
                    var opt = document.createElement("option");
                    opt.value = "INVERSIONES FINANCIERAS";
                    opt.textContent = "INVERSIONES FINANCIERAS";
                    opt.selected = true;
                    elTipo.appendChild(opt);
                } else if (dVal.indexOf("IFI") >= 0 || dVal.indexOf("INSTITUCION") >= 0) {
                    var options = [
                        "INVERSIONES FINANCIERAS",
                        "CUENTA DE AHORROS",
                        "CUENTA CORRIENTE"
                    ];
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione tipo";
                    elTipo.appendChild(defOpt);

                    var matched = false;
                    options.forEach(function (t) {
                        var opt = document.createElement("option");
                        opt.value = t;
                        opt.textContent = t;
                        if (currentTipo && (currentTipo.toUpperCase() === t || currentTipo.toUpperCase().indexOf(t.slice(0, 7)) >= 0)) {
                            opt.selected = true;
                            matched = true;
                        }
                        elTipo.appendChild(opt);
                    });
                } else {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione Dinero en primero";
                    elTipo.appendChild(defOpt);
                }

                syncInstitucionState();
            }

            function syncUbicacion(selectedPais, selectedInst) {
                var uVal = (elUbicacion.value || "").toUpperCase().trim();
                var currentPais = selectedPais !== undefined ? selectedPais : elPais.value;

                elPais.innerHTML = "";
                if (!uVal) {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione";
                    elPais.appendChild(defOpt);
                    renderInstitucionControl(true, selectedInst);
                    return;
                }

                var isEcu = uVal.indexOf("EXT") < 0;
                if (isEcu) {
                    var opt = document.createElement("option");
                    opt.value = "ECUADOR";
                    opt.textContent = "ECUADOR";
                    opt.selected = true;
                    elPais.appendChild(opt);
                } else {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione país del exterior";
                    elPais.appendChild(defOpt);
                    countriesExterior.forEach(function (p) {
                        var opt = document.createElement("option");
                        opt.value = p;
                        opt.textContent = p;
                        if (currentPais && (currentPais.toUpperCase() === p.toUpperCase() || p.toUpperCase().indexOf(currentPais.toUpperCase()) >= 0)) {
                            opt.selected = true;
                        }
                        elPais.appendChild(opt);
                    });
                }

                renderInstitucionControl(isEcu, selectedInst);
            }

            function renderInstitucionControl(isEcu, initialInstValue) {
                var currentControl = form.querySelector("#pat-field-nombreInstitucion");
                if (!currentControl) return;
                var parentDiv = currentControl.parentElement;
                var currentVal = initialInstValue !== undefined ? initialInstValue : currentControl.value;
                var labelEl = parentDiv ? parentDiv.querySelector("label") : null;

                if (isEcu) {
                    if (labelEl) {
                        labelEl.innerHTML = "Nombre de la institución financiera en el Ecuador <span aria-hidden='true'>*</span>";
                    }
                    if (currentControl.tagName.toLowerCase() !== "select") {
                        var select = document.createElement("select");
                        select.id = "pat-field-nombreInstitucion";
                        select.name = "nombreInstitucion";
                        parentDiv.replaceChild(select, currentControl);
                        currentControl = select;
                    }
                    currentControl.innerHTML = "<option value=''>Seleccione institución</option>";
                    var matched = false;
                    ifisEcuadorList.forEach(function (ifi) {
                        var opt = document.createElement("option");
                        opt.value = ifi;
                        opt.textContent = ifi;
                        if (currentVal && (currentVal.toUpperCase() === ifi.toUpperCase() || ifi.toUpperCase().indexOf(currentVal.toUpperCase()) >= 0)) {
                            opt.selected = true;
                            matched = true;
                        }
                        currentControl.appendChild(opt);
                    });
                    if (!matched && currentVal && currentVal.trim() !== "") {
                        var customOpt = document.createElement("option");
                        customOpt.value = currentVal;
                        customOpt.textContent = currentVal;
                        customOpt.selected = true;
                        currentControl.appendChild(customOpt);
                    }
                } else {
                    if (labelEl) {
                        labelEl.innerHTML = "Nombre de la institución financiera en el exterior u otro depositario";
                    }
                    if (currentControl.tagName.toLowerCase() !== "input") {
                        var input = document.createElement("input");
                        input.id = "pat-field-nombreInstitucion";
                        input.name = "nombreInstitucion";
                        input.type = "text";
                        input.maxLength = 250;
                        parentDiv.replaceChild(input, currentControl);
                        currentControl = input;
                    }
                    currentControl.value = currentVal || "";
                    currentControl.placeholder = "Ingrese nombre de la institución o depositario en el exterior";
                }

                syncInstitucionState();
            }

            function syncInstitucionState() {
                var currentControl = form.querySelector("#pat-field-nombreInstitucion");
                if (!currentControl) return;
                var dVal = (elDineroEn.value || "").toUpperCase();
                var isEfe = dVal.indexOf("EFE") >= 0 || dVal.indexOf("EFECTIVO") >= 0;
                var uVal = (elUbicacion.value || "").toUpperCase();
                var isEcu = uVal.indexOf("EXT") < 0;

                if (isEfe) {
                    currentControl.disabled = true;
                    currentControl.value = "";
                    currentControl.required = false;
                    currentControl.placeholder = "No aplica en efectivo";
                } else {
                    currentControl.disabled = false;
                    currentControl.required = isEcu;
                    if (!isEcu) {
                        currentControl.placeholder = "Ingrese nombre de la institución o depositario en el exterior";
                    }
                }
            }

            elDineroEn.addEventListener("change", function () {
                syncTipo();
            });

            elUbicacion.addEventListener("change", function () {
                syncUbicacion();
            });

            syncTipo(initVals.tipo);
            syncUbicacion(initVals.pais, initVals.nombreInstitucion);
        }

        function setupCategoryBHandlers(form, initialValues) {
            var elUbicacion = form.querySelector("#pat-field-ubicacion");
            var elPais = form.querySelector("#pat-field-pais");
            if (!elUbicacion || !elPais) return;

            var initVals = initialValues || {};

            function syncUbicacionB(selectedPais) {
                var uVal = (elUbicacion.value || "").toUpperCase().trim();
                var currentPais = selectedPais !== undefined ? selectedPais : elPais.value;

                elPais.innerHTML = "";
                if (!uVal) {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione";
                    elPais.appendChild(defOpt);
                    return;
                }

                var isEcu = uVal.indexOf("EXT") < 0;
                if (isEcu) {
                    var opt = document.createElement("option");
                    opt.value = "ECUADOR";
                    opt.textContent = "ECUADOR";
                    opt.selected = true;
                    elPais.appendChild(opt);
                } else {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione país del exterior";
                    elPais.appendChild(defOpt);
                    countriesExterior.forEach(function (p) {
                        var opt = document.createElement("option");
                        opt.value = p;
                        opt.textContent = p;
                        if (currentPais && (currentPais.toUpperCase() === p.toUpperCase() || p.toUpperCase().indexOf(currentPais.toUpperCase()) >= 0)) {
                            opt.selected = true;
                        }
                        elPais.appendChild(opt);
                    });
                }
            }

            elUbicacion.addEventListener("change", function () {
                syncUbicacionB();
            });

            syncUbicacionB(initVals.pais);
        }

        function setupCategoryGHandlers(form, initialValues) {
            var elUbicacion = form.querySelector("#pat-field-ubicacion");
            var elPais = form.querySelector("#pat-field-pais");
            var elProvincia = form.querySelector("#pat-field-provincia");
            var elCanton = form.querySelector("#pat-field-canton");
            if (!elUbicacion || !elPais || !elProvincia || !elCanton) return;

            var initVals = initialValues || {};

            function norm(s) {
                return String(s || "").toUpperCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").trim();
            }

            function syncUbicacionG(selectedPais) {
                var uVal = (elUbicacion.value || "").toUpperCase().trim();
                var currentPais = selectedPais !== undefined ? selectedPais : elPais.value;

                elPais.innerHTML = "";
                if (!uVal) {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione";
                    elPais.appendChild(defOpt);
                    disableProvinciaCanton("Seleccione");
                    return;
                }

                var isEcu = uVal.indexOf("EXT") < 0;
                if (isEcu) {
                    var opt = document.createElement("option");
                    opt.value = "ECUADOR";
                    opt.textContent = "ECUADOR";
                    opt.selected = true;
                    elPais.appendChild(opt);
                    enableProvincia(initVals.provincia, initVals.canton);
                } else {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione país del exterior";
                    elPais.appendChild(defOpt);
                    countriesExterior.forEach(function (p) {
                        var opt = document.createElement("option");
                        opt.value = p;
                        opt.textContent = p;
                        if (currentPais && (norm(currentPais) === norm(p) || norm(p).indexOf(norm(currentPais)) >= 0)) {
                            opt.selected = true;
                        }
                        elPais.appendChild(opt);
                    });
                    disableProvinciaCanton("No aplica en el exterior");
                }
            }

            function disableProvinciaCanton(label) {
                elProvincia.disabled = true;
                elProvincia.required = false;
                elProvincia.innerHTML = "<option value=''>" + label + "</option>";
                elProvincia.value = "";

                elCanton.disabled = true;
                elCanton.required = false;
                elCanton.innerHTML = "<option value=''>" + label + "</option>";
                elCanton.value = "";
            }

            function enableProvincia(savedProv, savedCanton) {
                elProvincia.disabled = false;
                elProvincia.required = true;
                elProvincia.innerHTML = "<option value=''>Seleccione provincia</option>";

                var currentProv = savedProv !== undefined ? savedProv : elProvincia.value;
                ecuadorProvincias.forEach(function (item) {
                    var opt = document.createElement("option");
                    opt.value = item.name;
                    opt.textContent = item.name;
                    if (currentProv && (norm(currentProv) === norm(item.name) || norm(currentProv) === norm(item.code))) {
                        opt.selected = true;
                    }
                    elProvincia.appendChild(opt);
                });

                if (currentProv && !Array.prototype.some.call(elProvincia.options, function (o) { return o.selected; })) {
                    var customOpt = document.createElement("option");
                    customOpt.value = currentProv;
                    customOpt.textContent = currentProv;
                    customOpt.selected = true;
                    elProvincia.appendChild(customOpt);
                }

                syncCanton(savedCanton);
            }

            function syncCanton(savedCanton) {
                var pVal = (elProvincia.value || "").toUpperCase().trim();
                var currentCanton = savedCanton !== undefined ? savedCanton : elCanton.value;

                elCanton.innerHTML = "";
                if (!pVal) {
                    elCanton.disabled = true;
                    elCanton.required = false;
                    elCanton.innerHTML = "<option value=''>Seleccione provincia primero</option>";
                    elCanton.value = "";
                    return;
                }

                elCanton.disabled = false;
                elCanton.required = true;
                var defOpt = document.createElement("option");
                defOpt.value = "";
                defOpt.textContent = "Seleccione cantón";
                elCanton.appendChild(defOpt);

                var matchKey = Object.keys(ecuadorCantonesPorProvincia).find(function (k) {
                    return norm(k) === norm(pVal);
                });

                var cantones = matchKey ? ecuadorCantonesPorProvincia[matchKey] : [];
                cantones.forEach(function (can) {
                    var opt = document.createElement("option");
                    opt.value = can;
                    opt.textContent = can;
                    if (currentCanton && norm(currentCanton) === norm(can)) {
                        opt.selected = true;
                    }
                    elCanton.appendChild(opt);
                });

                if (currentCanton && !Array.prototype.some.call(elCanton.options, function (o) { return o.selected; })) {
                    var customOpt = document.createElement("option");
                    customOpt.value = currentCanton;
                    customOpt.textContent = currentCanton;
                    customOpt.selected = true;
                    elCanton.appendChild(customOpt);
                }
            }

            elUbicacion.addEventListener("change", function () {
                syncUbicacionG();
            });

            elProvincia.addEventListener("change", function () {
                syncCanton();
            });

            syncUbicacionG(initVals.pais);
        }

        function setupCategoryIHandlers(form, initialValues) {
            var elTipoAcreedor = form.querySelector("#pat-field-tipoAcreedor");
            var elTipoIdent = form.querySelector("#pat-field-tipoIdentificacion");
            var elIdent = form.querySelector("#pat-field-identificacion");
            var elNombre = form.querySelector("#pat-field-nombreAcreedor");
            var elDomicilio = form.querySelector("#pat-field-domicilio");
            var elPais = form.querySelector("#pat-field-pais");
            if (!elTipoAcreedor || !elTipoIdent || !elDomicilio || !elPais) return;

            var initVals = initialValues || {};

            function norm(s) {
                return String(s || "").toUpperCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").trim();
            }

            function isIessType(val) {
                var u = (val || "").toUpperCase();
                return u.indexOf("IES") >= 0 || u.indexOf("IESS") >= 0 || u.indexOf("BIESS") >= 0;
            }

            function syncTipoIdent(savedTipoIdent) {
                var taVal = (elTipoAcreedor.value || "").toUpperCase().trim();
                var currentTipo = savedTipoIdent !== undefined ? savedTipoIdent : elTipoIdent.value;

                elTipoIdent.innerHTML = "";
                if (!taVal) {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione tipo de acreedor primero";
                    elTipoIdent.appendChild(defOpt);
                    elTipoIdent.disabled = true;
                    elTipoIdent.required = false;
                    return;
                }

                elTipoIdent.disabled = false;
                elTipoIdent.required = true;

                var isIess = isIessType(taVal);
                var options = [];
                if (taVal.indexOf("IFI") >= 0 || taVal.indexOf("FINANCIERA") >= 0) {
                    options = ["RUC", "IDENTIFICACION DEL EXTERIOR"];
                } else if (isIess) {
                    options = ["RUC"];
                } else if (taVal.indexOf("CRE") >= 0 || taVal.indexOf("MUTUO") >= 0) {
                    options = ["PASAPORTE", "CEDULA", "RUC", "IDENTIFICACION DEL EXTERIOR"];
                } else if (taVal.indexOf("OTR") >= 0 || taVal.indexOf("OTRO") >= 0) {
                    options = ["PASAPORTE", "CEDULA", "RUC", "IDENTIFICACION DEL EXTERIOR"];
                } else {
                    options = ["PASAPORTE", "CEDULA", "RUC", "IDENTIFICACION DEL EXTERIOR"];
                }

                var defOpt = document.createElement("option");
                defOpt.value = "";
                defOpt.textContent = "Seleccione";
                elTipoIdent.appendChild(defOpt);

                options.forEach(function (optVal) {
                    var opt = document.createElement("option");
                    opt.value = optVal;
                    opt.textContent = optVal;
                    if (currentTipo) {
                        var cNorm = norm(currentTipo);
                        var oNorm = norm(optVal);
                        if (cNorm === oNorm ||
                            (cNorm.indexOf("CEDULA") >= 0 && oNorm.indexOf("CEDULA") >= 0) ||
                            (cNorm.indexOf("EXTERIOR") >= 0 && oNorm.indexOf("EXTERIOR") >= 0) ||
                            (cNorm === "RUC" && oNorm === "RUC") ||
                            (cNorm.indexOf("PASAPORTE") >= 0 && oNorm.indexOf("PASAPORTE") >= 0)) {
                            opt.selected = true;
                        }
                    }
                    elTipoIdent.appendChild(opt);
                });

                if (options.length === 1) {
                    elTipoIdent.value = options[0];
                }

                // Autocompletar RUC y datos sugeridos cuando sea IESS / BIESS (siempre editable)
                if (isIess) {
                    if (elIdent) {
                        if (!elIdent.value || elIdent.value.trim() === "" || elIdent.value === "1760004650001") {
                            elIdent.value = "1768156470001";
                        }
                        elIdent.readOnly = false;
                        elIdent.disabled = false;
                    }
                    if (elNombre && (!elNombre.value || elNombre.value.trim() === "" || elNombre.value === "INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL - IESS")) {
                        elNombre.value = "BIESS - BANCO DEL INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL";
                    }
                    if (elDomicilio && (!elDomicilio.value || elDomicilio.value.trim() === "")) {
                        elDomicilio.value = "ECUADOR - LOCAL";
                        syncDomicilio("ECUADOR");
                    }
                } else {
                    if (elIdent) {
                        elIdent.readOnly = false;
                        elIdent.disabled = false;
                    }
                }
            }

            function syncDomicilio(selectedPais) {
                var dVal = (elDomicilio.value || "").toUpperCase().trim();
                var currentPais = selectedPais !== undefined ? selectedPais : elPais.value;

                elPais.innerHTML = "";
                if (!dVal) {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione";
                    elPais.appendChild(defOpt);
                    return;
                }

                var isEcu = dVal.indexOf("EXT") < 0;
                if (isEcu) {
                    var opt = document.createElement("option");
                    opt.value = "ECUADOR";
                    opt.textContent = "ECUADOR";
                    opt.selected = true;
                    elPais.appendChild(opt);
                } else {
                    var defOpt = document.createElement("option");
                    defOpt.value = "";
                    defOpt.textContent = "Seleccione país del exterior";
                    elPais.appendChild(defOpt);
                    countriesExterior.forEach(function (p) {
                        var opt = document.createElement("option");
                        opt.value = p;
                        opt.textContent = p;
                        if (currentPais && (norm(currentPais) === norm(p) || norm(p).indexOf(norm(currentPais)) >= 0)) {
                            opt.selected = true;
                        }
                        elPais.appendChild(opt);
                    });
                }
            }

            var previousTaVal = (elTipoAcreedor.value || "").toUpperCase().trim();

            elTipoAcreedor.addEventListener("change", function () {
                var currentTaVal = (elTipoAcreedor.value || "").toUpperCase().trim();
                var wasIess = isIessType(previousTaVal);
                var nowIess = isIessType(currentTaVal);

                if (nowIess) {
                    if (elIdent && (!elIdent.value || elIdent.value.trim() === "" || elIdent.value === "1760004650001")) {
                        elIdent.value = "1768156470001";
                    }
                    if (elNombre && (!elNombre.value || elNombre.value.trim() === "" || elNombre.value === "INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL - IESS")) {
                        elNombre.value = "BIESS - BANCO DEL INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL";
                    }
                    if (elDomicilio && (!elDomicilio.value || elDomicilio.value.trim() === "")) {
                        elDomicilio.value = "ECUADOR - LOCAL";
                        syncDomicilio("ECUADOR");
                    }
                } else if (wasIess && !nowIess) {
                    if (elIdent && (elIdent.value === "1768156470001" || elIdent.value === "1760004650001")) {
                        elIdent.value = "";
                    }
                    if (elNombre && (elNombre.value === "BIESS - BANCO DEL INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL" || elNombre.value === "INSTITUTO ECUATORIANO DE SEGURIDAD SOCIAL - IESS")) {
                        elNombre.value = "";
                    }
                }
                previousTaVal = currentTaVal;
                syncTipoIdent();
            });

            elDomicilio.addEventListener("change", function () {
                syncDomicilio();
            });

            syncTipoIdent(initVals.tipoIdentificacion);
            syncDomicilio(initVals.pais);

            if (elIdent) {
                elIdent.readOnly = false;
                elIdent.disabled = false;
            }
        }

        function openModal(category, record) {
            editingId = record ? record.id : null;
            var targetCategory = category || activeCategory;
            var schema = schemas[targetCategory];
            if (!schema) return;

            var values = record && record.campos ? record.campos : {};
            if (modalTitle) modalTitle.textContent = (record ? "Editar registro: " : "Nuevo registro: ") + categoryTitles[targetCategory];
            if (modalSubtitle) modalSubtitle.textContent = targetCategory + ". " + schema.title;

            if (form) {
                form.innerHTML = schema.fields.map(function (definition) {
                    return inputHtml(definition, values[definition.key]);
                }).join("");

                if (targetCategory === "A") {
                    setupCategoryAHandlers(form, values);
                } else if (targetCategory === "B" || targetCategory === "D" || targetCategory === "E" || targetCategory === "F" || targetCategory === "H") {
                    setupCategoryBHandlers(form, values);
                } else if (targetCategory === "G") {
                    setupCategoryGHandlers(form, values);
                } else if (targetCategory === "I") {
                    setupCategoryIHandlers(form, values);
                }
            }

            modal.setAttribute("data-modal-category", targetCategory);
            setValidationMessage("");
            modal.hidden = false;
            document.body.classList.add("patrimonial-modal-open");
            var first = form ? form.querySelector("input, select, textarea") : null;
            if (first) window.setTimeout(function () { first.focus(); }, 0);
        }

        function closeModal() {
            if (!modal) return;
            modal.hidden = true;
            editingId = null;
            modal.removeAttribute("data-modal-category");
            setValidationMessage("");
            document.body.classList.remove("patrimonial-modal-open");
        }

        function saveModal() {
            if (!validateModal()) return;

            var modalCat = modal.getAttribute("data-modal-category") || activeCategory;
            var values = {};
            Array.prototype.forEach.call(modalControls(), function (control) {
                if (!control.name) return;
                values[control.name] = (control.value == null ? "" : String(control.value)).trim();
            });

            var record = {
                id: editingId || uid(),
                categoria: modalCat,
                titulo: categoryTitles[modalCat],
                resumen: summaryFor(modalCat, values),
                valor: numericValue(values),
                campos: values
            };

            var index = records.findIndex(function (item) { return item.id === record.id; });
            if (index >= 0) records[index] = record;
            else records.push(record);

            persist();
            closeModal();
            render();

            var recalc = panel.querySelector("[id$='btnPatrimonialRecalcular']");
            if (recalc) {
                window.setTimeout(function () { recalc.click(); }, 0);
            }
        }

        // Generador de XML DIMM decPat
        function generarXmlDimm() {
            savePatrimonioDataFromInputs(false);
            var totals = calculateTotals();
            var recJ = getPatrimonioRecord();
            var j = (recJ && recJ.campos) ? recJ.campos : {};

            var meta = getTaxpayerMetadata();
            var anio = (j.xmlAnio && j.xmlAnio.trim()) || meta.anio || String(new Date().getFullYear());
            var tipoDec = j.xmlTipoDec || (panel.querySelector("#patXmlTipoDec") ? panel.querySelector("#patXmlTipoDec").value : "IND");
            var tipoIdent = j.xmlTipoIdent || meta.tipoIdent || "R";
            var numIdent = (j.xmlNumIdent && j.xmlNumIdent.trim()) || meta.ruc || "";
            var nombre = (j.xmlNombre && j.xmlNombre.trim()) || meta.nombre || "";
            var regularizacionActivos = j.xmlRegularizacion || "2";

            if (!numIdent || !nombre) {
                if (!numIdent) numIdent = prompt("Confirme o ingrese el RUC o Cédula del declarante para el XML SRI:", "");
                if (!nombre) nombre = prompt("Confirme o ingrese el Nombre o Razón Social del declarante para el XML SRI:", "");
                if (!numIdent || !nombre) {
                    alert("No se puede generar el archivo XML sin la identificación y nombre del declarante. Asegúrese de haber seleccionado al cliente en la venta.");
                    return;
                }
            }

            var valHijos = parseFloat(j.atribuibleHijos || 0) || 0;
            var valConyugal = parseFloat(j.sociedadConyugal || 0) || 0;
            var valIndividual = parseFloat(j.individual || 0) || 0;
            var sumaDist = valHijos + valConyugal + valIndividual;
            if (Math.abs(sumaDist - totals.patrimonio) > 0.01) {
                if (!confirm("Atención: La suma de la distribución patrimonial (" + formatCurrency(sumaDist) + ") no coincide exactamente con el Total Declarado (" + formatCurrency(totals.patrimonio) + "). ¿Desea generar el XML de todas formas?")) {
                    switchMainTab("patrimonio");
                    return;
                }
            }

            var valAnterior = parseFloat(j.anioAnterior || 0) || 0;
            var crecimientoPat = totals.patrimonio > valAnterior ? (totals.patrimonio - valAnterior) : 0;
            if (crecimientoPat > 0 && !j.justificVariacion) {
                alert("Al existir crecimiento patrimonial (" + formatCurrency(crecimientoPat) + "), el SRI exige seleccionar una justificación de la variación patrimonial.");
                switchMainTab("patrimonio");
                var elJ = panel.querySelector("#patJustificVariacion");
                if (elJ) elJ.focus();
                return;
            }

            // Helpers de mapeo DIMM
            function toCodPais(nombrePais) {
                if (!nombrePais) return "593";
                var p = String(nombrePais).trim();
                return countryCodes[p] || countryCodes[p.toUpperCase()] || "593";
            }
            function toCodProvincia(prov) {
                if (!prov) return "17";
                var pNorm = String(prov).toUpperCase().normalize("NFD").replace(/[\u0300-\u036f]/g, "").trim();
                var found = ecuadorProvincias.find(function (it) {
                    return it.name === pNorm || it.code === pNorm;
                });
                return found ? found.code : (pNorm.match(/^\d+$/) ? pNorm : "17");
            }
            function toUbicacion(ubicacion) {
                if (!ubicacion) return "ECU";
                var u = String(ubicacion).toUpperCase();
                return (u.indexOf("EXT") >= 0) ? "EXT" : "ECU";
            }
            function getIfiCode(name) {
                if (!name) return "1134";
                var s = String(name).trim();
                var match = s.match(/^(\d+)/);
                if (match) return match[1];
                var u = s.toUpperCase();
                if (u.indexOf("PICHINCHA") >= 0) return "1027";
                if (u.indexOf("GUAYAQUIL") >= 0) return "1017";
                if (u.indexOf("PACIFICO") >= 0 || u.indexOf("PACÍFICO") >= 0) return "1021";
                if (u.indexOf("PRODUBANCO") >= 0) return "1047";
                if (u.indexOf("BOLIVARIANO") >= 0) return "1032";
                if (u.indexOf("INTERNACIONAL") >= 0) return "1034";
                if (u.indexOf("AUSTRO") >= 0) return "1042";
                if (u.indexOf("SOLIDARIO") >= 0) return "1045";
                if (u.indexOf("RUMIÑAHUI") >= 0 || u.indexOf("RUMINAHUI") >= 0) return "1046";
                if (u.indexOf("PROCREDIT") >= 0) return "1052";
                if (u.indexOf("LOJA") >= 0) return "1040";
                if (u.indexOf("MACHALA") >= 0) return "1041";
                if (u.indexOf("DINERS") >= 0) return "1051";
                if (u.indexOf("BANECUADOR") >= 0) return "1070";
                if (u.indexOf("BIESS") >= 0) return "1073";
                if (u.indexOf("JEP") >= 0 || u.indexOf("PROGRESISTA") >= 0) return "2001";
                if (u.indexOf("POLICIA") >= 0 || u.indexOf("POLICÍA") >= 0) return "2002";
                if (u.indexOf("29 DE OCTUBRE") >= 0) return "2003";
                return "1134";
            }
            function toRelacionada(val) {
                return val === "Sí" ? "1" : "2";
            }
            function toTipoIdent(val) {
                var v = String(val || "").toUpperCase();
                if (v.indexOf("RUC") >= 0) return "R";
                if (v.indexOf("PASAPORTE") >= 0) return "P";
                if (v.indexOf("EXTERIOR") >= 0) return "E";
                return "C"; // Cédula
            }
            function toFechaInscripcion(f) {
                if (!f) return "01/01/" + anio;
                if (f.indexOf("-") > 0) {
                    var parts = f.split("-");
                    if (parts.length === 3) return parts[2] + "/" + parts[1] + "/" + parts[0];
                }
                return f;
            }

            var xml = [];
            xml.push('<?xml version="1.0" encoding="UTF-8"?>');
            xml.push('<decPat>');
            xml.push('  <anio>' + escapeXml(anio) + '</anio>');
            xml.push('  <tipoDec>' + escapeXml(tipoDec) + '</tipoDec>');
            xml.push('  <tipoIdent>' + escapeXml(tipoIdent) + '</tipoIdent>');
            xml.push('  <numIdent>' + escapeXml(numIdent) + '</numIdent>');
            xml.push('  <nombre>' + escapeXml(nombre) + '</nombre>');
            if (tipoDec === 'CON' && (j.xmlPoseeConyuge || 'SI') === 'SI' && j.xmlNumIdentConyuge) {
                xml.push('  <conyuge>');
                xml.push('    <tipoIdent>' + escapeXml(j.xmlTipoIdentConyuge || 'C') + '</tipoIdent>');
                xml.push('    <numIdent>' + escapeXml(j.xmlNumIdentConyuge) + '</numIdent>');
                xml.push('    <nombre>' + escapeXml(j.xmlNombreConyuge || '') + '</nombre>');
                xml.push('  </conyuge>');
            }
            xml.push('  <regularizacionActivos>' + escapeXml(regularizacionActivos) + '</regularizacionActivos>');
            xml.push('  <totalCreditos>' + formatNumber2Dec(totals.totalCreditos) + '</totalCreditos>');
            xml.push('  <totalDerechos>' + formatNumber2Dec(totals.totalDerechos) + '</totalDerechos>');

            // Patrimonio
            xml.push('  <patrimonio>');
            xml.push('    <totalDeclarado>' + formatNumber2Dec(totals.patrimonio) + '</totalDeclarado>');
            xml.push('    <atribuibleHijos>' + formatNumber2Dec(valHijos) + '</atribuibleHijos>');
            xml.push('    <sociedadConyugal>' + formatNumber2Dec(valConyugal) + '</sociedadConyugal>');
            xml.push('    <individual>' + formatNumber2Dec(valIndividual) + '</individual>');
            xml.push('    <anioAnterior>' + formatNumber2Dec(valAnterior) + '</anioAnterior>');
            xml.push('    <crecimientoPat>' + formatNumber2Dec(crecimientoPat) + '</crecimientoPat>');
            if (crecimientoPat > 0 && j.justificVariacion) {
                xml.push('    <justificacion>');
                xml.push('      <detalleJustificacion>');
                xml.push('        <justificVariacion>' + escapeXml(j.justificVariacion) + '</justificVariacion>');
                xml.push('      </detalleJustificacion>');
                xml.push('    </justificacion>');
            }
            xml.push('  </patrimonio>');

            // Dinero (Cat A)
            var catA = categoryRecords("A");
            if (catA.length > 0) {
                xml.push('  <dinero>');
                catA.forEach(function (it) {
                    var c = it.campos || {};
                    var dineroEn = "EFE";
                    var ti = (c.tipoIngreso || "").toUpperCase();
                    if (ti.indexOf("INSTITUCION") >= 0 || ti.indexOf("IFI") >= 0) dineroEn = "IFI";
                    else if (ti.indexOf("DEPOSITARIO") >= 0 || ti.indexOf("OTR") >= 0) dineroEn = "OTR";

                    var tipoInv = "1";
                    var tipoNorm = (c.tipo || "").toUpperCase();
                    if (tipoNorm.indexOf("INVERSION") >= 0) tipoInv = "2";
                    else if (tipoNorm.indexOf("AHORRO") >= 0) tipoInv = "3";
                    else if (tipoNorm.indexOf("CORRIENTE") >= 0) tipoInv = "4";
                    else if (tipoNorm.indexOf("OTRO") >= 0) tipoInv = "5";

                    var isEcu = toUbicacion(c.ubicacion) === "ECU";

                    xml.push('    <detalleDinero>');
                    xml.push('      <dineroEn>' + dineroEn + '</dineroEn>');
                    xml.push('      <tipoInversion>' + tipoInv + '</tipoInversion>');
                    xml.push('      <ubicacion>' + (isEcu ? "ECU" : "EXT") + '</ubicacion>');
                    xml.push('      <pais>' + toCodPais(c.pais) + '</pais>');
                    if (dineroEn === "IFI" && isEcu) {
                        xml.push('      <ifiEcuador>' + escapeXml(getIfiCode(c.nombreInstitucion)) + '</ifiEcuador>');
                    }
                    xml.push('      <tipoMoneda>' + (c.moneda === "USD" ? "DOLAR" : (c.moneda || "DOLAR")) + '</tipoMoneda>');
                    xml.push('      <saldo>' + formatNumber2Dec(c.saldo || it.valor) + '</saldo>');
                    xml.push('      <partesRelacionadas>' + toRelacionada(c.parteRelacionada) + '</partesRelacionadas>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleDinero>');
                });
                xml.push('  </dinero>');
            }

            // Inversiones (Cat B)
            var catB = categoryRecords("B");
            if (catB.length > 0) {
                xml.push('  <inversiones>');
                catB.forEach(function (it) {
                    var c = it.campos || {};
                    var tipoInv = "1";
                    if ((c.tipoInversion || "").indexOf("Fondos de inversión") >= 0) tipoInv = "2";
                    else if ((c.tipoInversion || "").indexOf("Fideicomisos") >= 0) tipoInv = "3";
                    else if ((c.tipoInversion || "").indexOf("complementarios") >= 0) tipoInv = "4";
                    else if ((c.tipoInversion || "").indexOf("sin fines") >= 0) tipoInv = "5";

                    xml.push('    <detalleInversiones>');
                    xml.push('      <tipoInversion>' + tipoInv + '</tipoInversion>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <valor>' + formatNumber2Dec(c.valor || it.valor) + '</valor>');
                    xml.push('      <codpais>' + toCodPais(c.pais) + '</codpais>');
                    xml.push('      <nombempresa>' + escapeXml(c.nombreEntidad || "EMPRESA") + '</nombempresa>');
                    if (c.porcentaje) xml.push('      <porcentpart>' + parseFloat(c.porcentaje).toFixed(6) + '</porcentpart>');
                    if (c.numeroAcciones) xml.push('      <numAcc>' + escapeXml(c.numeroAcciones) + '</numAcc>');
                    xml.push('      <relacionadas>' + toRelacionada(c.parteRelacionada) + '</relacionadas>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleInversiones>');
                });
                xml.push('  </inversiones>');
            }

            // Cuentas por cobrar (Cat C)
            var catC = categoryRecords("C");
            if (catC.length > 0) {
                xml.push('  <ctasXCobrar>');
                catC.forEach(function (it) {
                    var c = it.campos || {};
                    xml.push('    <detalleCtasXCobrar>');
                    xml.push('      <nombreDeudor>' + escapeXml(c.nombreDeudor || "DEUDOR") + '</nombreDeudor>');
                    xml.push('      <tipoDeudor>' + (c.tipoDeudor === "Persona jurídica" ? "2" : "1") + '</tipoDeudor>');
                    xml.push('      <tipoIdentificacion>' + toTipoIdent(c.tipoIdentificacion) + '</tipoIdentificacion>');
                    xml.push('      <numeroIdentificacion>' + escapeXml(c.identificacion || "9999999999") + '</numeroIdentificacion>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <pais>' + toCodPais(c.pais) + '</pais>');
                    xml.push('      <partesRelacionadas>' + toRelacionada(c.parteRelacionada) + '</partesRelacionadas>');
                    xml.push('      <saldo>' + formatNumber2Dec(c.saldo || it.valor) + '</saldo>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleCtasXCobrar>');
                });
                xml.push('  </ctasXCobrar>');
            }

            // Vehículos (Cat E)
            var catE = categoryRecords("E");
            if (catE.length > 0) {
                xml.push('  <vehiculos>');
                catE.forEach(function (it) {
                    var c = it.campos || {};
                    var tipoV = "1";
                    if (c.tipoVehiculo === "Nave") tipoV = "2";
                    else if (c.tipoVehiculo === "Aeronave") tipoV = "3";

                    xml.push('    <detalleVehiculos>');
                    xml.push('      <tipoVehiculo>' + tipoV + '</tipoVehiculo>');
                    xml.push('      <placa>' + escapeXml(c.registro || "S/P") + '</placa>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <pais>' + toCodPais(c.pais) + '</pais>');
                    xml.push('      <valor>' + formatNumber2Dec(c.valor || it.valor) + '</valor>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleVehiculos>');
                });
                xml.push('  </vehiculos>');
            }

            // Otros bienes muebles (Cat D)
            var catD = categoryRecords("D");
            if (catD.length > 0) {
                xml.push('  <otrosBienes>');
                catD.forEach(function (it) {
                    var c = it.campos || {};
                    var tipoB = "1";
                    if (c.tipoBien === "Inventario de mercaderías") tipoB = "2";
                    else if (c.tipoBien === "Activo biológico, incluye semovientes") tipoB = "3";
                    else if (c.tipoBien === "Muebles, enseres y otros") tipoB = "4";
                    else if (c.tipoBien === "Plantas productoras") tipoB = "5";
                    else if (c.tipoBien === "Construcciones en curso") tipoB = "6";

                    xml.push('    <detalleOtrosBienes>');
                    xml.push('      <tipoBien>' + tipoB + '</tipoBien>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <pais>' + toCodPais(c.pais) + '</pais>');
                    xml.push('      <valor>' + formatNumber2Dec(c.valor || it.valor) + '</valor>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleOtrosBienes>');
                });
                xml.push('  </otrosBienes>');
            }

            // Inmuebles (Cat G)
            var catG = categoryRecords("G");
            if (catG.length > 0) {
                xml.push('  <bienesInmuebles>');
                catG.forEach(function (it) {
                    var c = it.campos || {};
                    var tipoI = "1";
                    if (c.tipoInmueble === "Departamento") tipoI = "2";
                    else if (c.tipoInmueble === "Terreno") tipoI = "3";
                    else if (c.tipoInmueble === "Oficina") tipoI = "4";
                    else if (c.tipoInmueble === "Local comercial") tipoI = "5";
                    else if (c.tipoInmueble === "Almacenera o bodega") tipoI = "6";
                    else if (c.tipoInmueble === "Propiedad rural") tipoI = "7";
                    else if (c.tipoInmueble === "Otro") tipoI = "9";

                    xml.push('    <detalleBienesInmuebles>');
                    xml.push('      <tipoInmueble>' + tipoI + '</tipoInmueble>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <codPais>' + toCodPais(c.pais) + '</codPais>');
                    if (toUbicacion(c.ubicacion) === "ECU" && c.provincia) xml.push('      <provincia>' + escapeXml(toCodProvincia(c.provincia)) + '</provincia>');
                    if (toUbicacion(c.ubicacion) === "ECU" && c.canton) xml.push('      <canton>' + escapeXml(c.canton) + '</canton>');
                    xml.push('      <fechaInscripcion>' + toFechaInscripcion(c.fechaInscripcion) + '</fechaInscripcion>');
                    xml.push('      <claveCat>' + escapeXml(c.claveCatastral || "S/C") + '</claveCat>');
                    xml.push('      <valor>' + formatNumber2Dec(c.valor || it.valor) + '</valor>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleBienesInmuebles>');
                });
                xml.push('  </bienesInmuebles>');
            }

            // Pasivos (Cat I)
            var catI = categoryRecords("I");
            if (catI.length > 0) {
                xml.push('  <pasivo>');
                catI.forEach(function (it) {
                    var c = it.campos || {};
                    var tipoA = "CRE";
                    var taU = (c.tipoAcreedor || "").toUpperCase();
                    if (taU.indexOf("IFI") >= 0 || taU.indexOf("FINANCIERA") >= 0) tipoA = "IFI";
                    else if (taU.indexOf("IES") >= 0 || taU.indexOf("IESS") >= 0 || taU.indexOf("BIESS") >= 0) tipoA = "IES";
                    else if (taU.indexOf("OTR") >= 0 || taU.indexOf("OTRO") >= 0) tipoA = "OTR";
                    else if (taU.indexOf("CRE") >= 0 || taU.indexOf("MUTUO") >= 0) tipoA = "CRE";

                    xml.push('    <detallePasivo>');
                    xml.push('      <tipoAcreedor>' + tipoA + '</tipoAcreedor>');
                    xml.push('      <domicilioAcreedor>' + toUbicacion(c.domicilio) + '</domicilioAcreedor>');
                    xml.push('      <valorDeuda>' + formatNumber2Dec(c.saldo || it.valor) + '</valorDeuda>');
                    xml.push('      <paisAcreedor>' + toCodPais(c.pais) + '</paisAcreedor>');
                    xml.push('      <nombreAcreedor>' + escapeXml(c.nombreAcreedor || "ACREEDOR") + '</nombreAcreedor>');
                    xml.push('      <tipoIdentificacionAcreedor>' + toTipoIdent(c.tipoIdentificacion) + '</tipoIdentificacionAcreedor>');
                    xml.push('      <numeroIdentificacionAcreedor>' + escapeXml(c.identificacion || "9999999999") + '</numeroIdentificacionAcreedor>');
                    if (c.registroBancoCentral) xml.push('      <numeroRegistroBancoCentral>' + escapeXml(c.registroBancoCentral) + '</numeroRegistroBancoCentral>');
                    xml.push('      <partesRelacionadas>' + toRelacionada(c.parteRelacionada) + '</partesRelacionadas>');
                    xml.push('    </detallePasivo>');
                });
                xml.push('  </pasivo>');
            }

            // Otros Activos (Cat H)
            var catH = categoryRecords("H");
            if (catH.length > 0) {
                xml.push('  <otrosActivos>');
                catH.forEach(function (it) {
                    var c = it.campos || {};
                    xml.push('    <detalleOtrosActivos>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <pais>' + toCodPais(c.pais) + '</pais>');
                    xml.push('      <descripcion>' + escapeXml(c.descripcion || "OTRO ACTIVO") + '</descripcion>');
                    xml.push('      <valorTotal>' + formatNumber2Dec(c.valor || it.valor) + '</valorTotal>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleOtrosActivos>');
                });
                xml.push('  </otrosActivos>');
            }

            // Derechos (Cat F)
            var catF = categoryRecords("F");
            if (catF.length > 0) {
                xml.push('  <derechos>');
                catF.forEach(function (it) {
                    var c = it.campos || {};
                    var tipoD = "1";
                    if (c.tipoDerecho === "Uso") tipoD = "2";
                    else if (c.tipoDerecho === "Habitación") tipoD = "3";
                    else if (c.tipoDerecho === "Propiedad intelectual") tipoD = "4";
                    else if (c.tipoDerecho === "Plusvalía o goodwill") tipoD = "5";
                    else if (c.tipoDerecho === "Marcas y patentes") tipoD = "6";
                    else if (c.tipoDerecho === "Derechos en acuerdos de concesión") tipoD = "7";
                    else if (c.tipoDerecho === "Otros") tipoD = "8";

                    xml.push('    <detalleDerechos>');
                    xml.push('      <tipoDerecho>' + tipoD + '</tipoDerecho>');
                    xml.push('      <ubicacion>' + toUbicacion(c.ubicacion) + '</ubicacion>');
                    xml.push('      <pais>' + toCodPais(c.pais) + '</pais>');
                    xml.push('      <valor>' + formatNumber2Dec(c.valor || it.valor) + '</valor>');
                    xml.push('      <regularizacionActivos>2</regularizacionActivos>');
                    xml.push('    </detalleDerechos>');
                });
                xml.push('  </derechos>');
            }

            xml.push('</decPat>');
            var xmlContent = xml.join('\r\n');

            // Descargar archivo XML
            var fileName = "decPat_" + numIdent + "_" + anio + ".xml";
            var blob = new Blob([xmlContent], { type: "application/xml;charset=utf-8" });
            if (window.navigator && window.navigator.msSaveOrOpenBlob) {
                window.navigator.msSaveOrOpenBlob(blob, fileName);
            } else {
                var a = document.createElement("a");
                a.href = URL.createObjectURL(blob);
                a.download = fileName;
                document.body.appendChild(a);
                a.click();
                document.body.removeChild(a);
                URL.revokeObjectURL(a.href);
            }

            alert("El archivo XML oficial SRI (" + fileName + ") se generó y descargó exitosamente.");
        }

        // EVENT LISTENERS DEL PANEL
        panel.addEventListener("click", function (event) {
            // Pestañas principales
            var mainTabBtn = event.target.closest("[data-patrimonial-main-tab]");
            if (mainTabBtn) {
                switchMainTab(mainTabBtn.getAttribute("data-patrimonial-main-tab"));
                return;
            }

            // Navegación entre pestañas
            var navBtn = event.target.closest("[data-nav-to]");
            if (navBtn) {
                switchMainTab(navBtn.getAttribute("data-nav-to"));
                return;
            }

            // Selección desde la tabla de resumen DIMM Activos
            var selectCatBtn = event.target.closest("[data-select-category]");
            if (selectCatBtn) {
                activeCategory = selectCatBtn.getAttribute("data-select-category");
                try {
                    window.sessionStorage.setItem("anexo-patrimonial-categoria", activeCategory);
                } catch (e) { }
                render();
                return;
            }

            var catRow = event.target.closest("tr[data-cat-row]");
            if (catRow && !event.target.closest("button")) {
                activeCategory = catRow.getAttribute("data-cat-row");
                try {
                    window.sessionStorage.setItem("anexo-patrimonial-categoria", activeCategory);
                } catch (e) { }
                render();
                return;
            }

            // Tarjetas de Activos A-H (solo seleccionar la categoría para ver su detalle)
            var card = event.target.closest("[data-patrimonial-category]");
            if (card) {
                activeCategory = card.getAttribute("data-patrimonial-category");
                try {
                    window.sessionStorage.setItem("anexo-patrimonial-categoria", activeCategory);
                } catch (e) { }
                render();
                return;
            }

            // Agregar registro genérico en Activos
            if (event.target.closest("[data-patrimonial-add]")) {
                openModal(activeCategory, null);
                return;
            }

            // Agregar nuevo pasivo (Cat I)
            if (event.target.closest("[data-patrimonial-add-pasivo]")) {
                openModal("I", null);
                return;
            }

            // Editar pasivo
            var editPasivo = event.target.closest("[data-edit-pasivo]");
            if (editPasivo) {
                var itemPasivo = records.find(function (c) { return c.id === editPasivo.getAttribute("data-edit-pasivo"); });
                if (itemPasivo) openModal("I", itemPasivo);
                return;
            }

            // Editar registro de Activos
            var edit = event.target.closest("[data-edit]");
            if (edit) {
                var item = records.find(function (candidate) { return candidate.id === edit.getAttribute("data-edit"); });
                if (item) openModal(item.categoria, item);
                return;
            }

            // Eliminar registro
            var remove = event.target.closest("[data-delete]");
            if (remove) {
                var id = remove.getAttribute("data-delete");
                if (window.confirm("¿Eliminar este registro patrimonial?")) {
                    records = records.filter(function (item) { return item.id !== id; });
                    persist();
                    render();
                    var recalcButton = panel.querySelector("[id$='btnPatrimonialRecalcular']");
                    if (recalcButton) recalcButton.click();
                }
                return;
            }

            // Cerrar / Guardar modal
            if (event.target.closest("[data-patrimonial-close]")) closeModal();
            if (event.target.closest("[data-patrimonial-save]")) saveModal();

            // Auto-cuadrar individual
            if (event.target.closest("#btnAutoCuadrarIndividual")) {
                autoCuadrarIndividual();
                return;
            }

            // Guardar datos de patrimonio
            if (event.target.closest("[data-patrimonial-save-patrimonio]")) {
                savePatrimonioDataFromInputs(true);
                alert("Datos de la declaración patrimonial actualizados correctamente.");
                return;
            }

            // Descargar XML
            if (event.target.closest("[data-patrimonial-download-xml]")) {
                generarXmlDimm();
                return;
            }
        });

        // Inputs en pestaña Patrimonio (recalcular en tiempo real)
        panel.addEventListener("input", function (event) {
            var target = event.target;
            if (!target) return;

            if (target.matches("#patAtribuibleHijos, #patSociedadConyugal, #patIndividual, #patAnioAnterior, #patJustificVariacion, #patXmlAnio, #patXmlTipoDec, #patXmlTipoIdent, #patXmlNumIdent, #patXmlNombre, #patXmlRegularizacion")) {
                savePatrimonioDataFromInputs(false);
            }
        });

        panel.addEventListener("change", function (event) {
            var target = event.target;
            if (!target) return;

            if (target.matches("#patAtribuibleHijos, #patSociedadConyugal, #patIndividual, #patAnioAnterior, #patJustificVariacion, #patXmlAnio, #patXmlTipoDec, #patXmlTipoIdent, #patXmlNumIdent, #patXmlNombre, #patXmlRegularizacion")) {
                savePatrimonioDataFromInputs(false);
            }
        });

        // Controles de encabezado fiscal (Tipo de declaración y Cónyuge estilo DIMM)
        document.addEventListener("change", function (event) {
            var target = event.target;
            if (!target) return;

            if (target.matches("#patTopXmlTipoDec, input[name='patPoseeConyuge'], #patConyugeTipoIdent, #patConyugeNumIdent, #patConyugeNombre")) {
                updateConyugalCardVisibility();
                savePatrimonioDataFromInputs(false);
            }
        });

        document.addEventListener("input", function (event) {
            var target = event.target;
            if (!target) return;

            if (target.matches("#patConyugeNumIdent, #patConyugeNombre")) {
                savePatrimonioDataFromInputs(false);
            }
        });

        // Validaciones del modal form
        if (form) {
            form.addEventListener("input", function (event) {
                var control = event.target;
                if (!control || !control.matches("input, select, textarea")) return;
                control.classList.remove("is-invalid");
                control.setAttribute("aria-invalid", "false");
                if (!form.querySelector(".is-invalid")) setValidationMessage("");
            });

            form.addEventListener("change", function (event) {
                var control = event.target;
                if (!control || !control.matches("input, select, textarea")) return;
                control.classList.remove("is-invalid");
                control.setAttribute("aria-invalid", "false");
            });
        }

        if (modal) {
            modal.addEventListener("click", function (event) {
                if (event.target === modal) closeModal();
            });
        }

        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && modal && !modal.hidden) closeModal();
        });

        // Inicializar controles de tipo de declaración y cónyuge en encabezado fiscal
        var jRecInit = getPatrimonioRecord();
        if (jRecInit && jRecInit.campos) {
            var elTopTipoDec = document.getElementById("patTopXmlTipoDec");
            if (elTopTipoDec && jRecInit.campos.xmlTipoDec) {
                elTopTipoDec.value = jRecInit.campos.xmlTipoDec;
            }
            var elPoseeSi = document.getElementById("patPoseeConyugeSi");
            var elPoseeNo = document.getElementById("patPoseeConyugeNo");
            if (elPoseeSi && elPoseeNo) {
                if (jRecInit.campos.xmlPoseeConyuge === "NO") elPoseeNo.checked = true;
                else elPoseeSi.checked = true;
            }
            var elConyugeTipo = document.getElementById("patConyugeTipoIdent");
            var elConyugeNum = document.getElementById("patConyugeNumIdent");
            var elConyugeNom = document.getElementById("patConyugeNombre");
            if (elConyugeTipo && jRecInit.campos.xmlTipoIdentConyuge) elConyugeTipo.value = jRecInit.campos.xmlTipoIdentConyuge;
            if (elConyugeNum && jRecInit.campos.xmlNumIdentConyuge) elConyugeNum.value = jRecInit.campos.xmlNumIdentConyuge;
            if (elConyugeNom && jRecInit.campos.xmlNombreConyuge) elConyugeNom.value = jRecInit.campos.xmlNombreConyuge;
        }
        updateConyugalCardVisibility();

        switchMainTab(activeMainTab);
    }

    function initAll() {
        var panels = document.querySelectorAll(".patrimonial-panel");
        Array.prototype.forEach.call(panels, function (panel) {
            try {
                initPanel(panel);
            } catch (error) {
                panel.removeAttribute("data-patrimonial-ready");
                if (window.console && window.console.error)
                    window.console.error("No fue posible inicializar el Anexo Patrimonial.", error);
            }
        });
    }

    var microsoftAjaxHooked = false;

    function hookMicrosoftAjax() {
        if (microsoftAjaxHooked || !window.Sys || !window.Sys.Application)
            return;

        microsoftAjaxHooked = true;
        window.Sys.Application.add_load(initAll);
    }

    function bootstrap() {
        hookMicrosoftAjax();
        initAll();
    }

    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", bootstrap);
    else
        bootstrap();

    window.addEventListener("load", bootstrap);

    window.AnexoPatrimonial = { init: initAll, bootstrap: bootstrap };
})(window, document);
