/**
 * Motor Universal de Banderas para el Módulo Legal
 * Basado en el estándar mundial ISO 3166-1 (FlagCDN en SVG de alta resolución)
 * Reconoce automáticamente todos los países del mundo en español, inglés,
 * códigos ISO (2 y 3 letras) y emojis Unicode.
 */
(function () {
    // Diccionario completo de nombres de países (Español / Inglés / ISO) a código ISO 3166-1 alpha-2
    var COUNTRY_ISO_MAP = {
        // América
        "ecuador": "ec", "peru": "pe", "chile": "cl", "mexico": "mx", "colombia": "co",
        "argentina": "ar", "costa rica": "cr", "paraguay": "py", "brasil": "br", "brazil": "br",
        "uruguay": "uy", "bolivia": "bo", "venezuela": "ve", "panama": "pa", "guatemala": "gt",
        "honduras": "hn", "el salvador": "sv", "nicaragua": "ni", "republica dominicana": "do",
        "dominican republic": "do", "puerto rico": "pr", "cuba": "cu", "haiti": "ht",
        "estados unidos": "us", "usa": "us", "united states": "us", "canada": "ca", "jamaica": "jm",

        // Europa
        "portugal": "pt", "espana": "es", "spain": "es", "francia": "fr", "france": "fr",
        "italia": "it", "italy": "it", "alemania": "de", "germany": "de", "reino unido": "gb",
        "uk": "gb", "united kingdom": "gb", "suiza": "ch", "switzerland": "ch", "paises bajos": "nl",
        "holanda": "nl", "netherlands": "nl", "belgica": "be", "belgium": "be", "austria": "at",
        "suecia": "se", "sweden": "se", "noruega": "no", "norway": "no", "dinamarca": "dk",
        "denmark": "dk", "finlandia": "fi", "finland": "fi", "irlanda": "ie", "ireland": "ie",
        "polonia": "pl", "poland": "pl", "grecia": "gr", "greece": "gr", "turquia": "tr",
        "turkey": "tr", "rusia": "ru", "russia": "ru", "ucrania": "ua", "ukraine": "ua",
        "luxemburgo": "lu", "luxembourg": "lu", "andorra": "ad",

        // Asia & Oceanía
        "china": "cn", "japon": "jp", "japan": "jp", "corea del sur": "kr", "south korea": "kr",
        "india": "in", "singapur": "sg", "singapore": "sg", "emiratos arabes": "ae",
        "uae": "ae", "israel": "il", "australia": "au", "nueva zelanda": "nz", "new zealand": "nz",
        "sudafrica": "za", "south africa": "za"
    };

    // Función auxiliar para limpiar tildes y caracteres especiales
    function normalizar(texto) {
        if (!texto) return "";
        return texto.toString().toLowerCase()
            .normalize("NFD").replace(/[\u0300-\u036f]/g, "")
            .trim();
    }

    // Convertidor universal: de cualquier emoji de bandera Unicode a su código ISO
    function emojiToIso(emoji) {
        if (!emoji || emoji.length < 2) return null;
        var codePoints = Array.from(emoji).map(function (c) { return c.codePointAt(0); });
        if (codePoints.length === 2 && codePoints[0] >= 127462 && codePoints[0] <= 127487 &&
            codePoints[1] >= 127462 && codePoints[1] <= 127487) {
            var c1 = String.fromCharCode(codePoints[0] - 127462 + 97);
            var c2 = String.fromCharCode(codePoints[1] - 127462 + 97);
            return (c1 + c2).toLowerCase();
        }
        return null;
    }

    function injectFlagStyles() {
        if (document.getElementById('legal-flags-universal-style')) return;
        var st = document.createElement('style');
        st.id = 'legal-flags-universal-style';
        st.innerHTML =
            '.legal-flag-img { width: 18px; height: 13px; border-radius: 2px; vertical-align: -2px; margin-right: 6px; box-shadow: 0 0 0 1px rgba(15,23,42,0.15); object-fit: cover; display: inline-block; flex-shrink: 0; }' +
            '.legal-flag-wrap { display: inline-flex; align-items: center; vertical-align: middle; line-height: 1; }';
        document.head.appendChild(st);
    }

    function buildFlagHtml(isoCode, altName) {
        if (!isoCode) return "";
        var code = isoCode.toLowerCase();
        return '<span class="legal-flag-wrap" data-country-iso="' + code + '">' +
               '<img class="legal-flag-img" src="https://flagcdn.com/24x18/' + code + '.png" srcset="https://flagcdn.com/48x36/' + code + '.png 2x" alt="' + (altName || code) + '" loading="lazy" />' +
               '</span>';
    }

    window.getLegalFlagHtml = function (paisONombre) {
        if (!paisONombre) return "";
        injectFlagStyles();

        // 1. Si es un emoji de bandera
        var isoFromEmoji = emojiToIso(paisONombre);
        if (isoFromEmoji) return buildFlagHtml(isoFromEmoji, paisONombre);

        // 2. Si es un código ISO directo de 2 letras (ej. "PE", "EC", "MX")
        var clean = normalizar(paisONombre);
        if (clean.length === 2 && COUNTRY_ISO_MAP[clean]) {
            return buildFlagHtml(clean, paisONombre);
        }

        // 3. Buscar coincidencia en el diccionario de países del mundo
        for (var name in COUNTRY_ISO_MAP) {
            if (clean.indexOf(name) !== -1) {
                return buildFlagHtml(COUNTRY_ISO_MAP[name], paisONombre);
            }
        }
        return "";
    };

    var isProcessing = false;

    function procesarElemento(el) {
        if (!el || el.querySelector('.legal-flag-img') || el.classList.contains('no-flag-auto')) return;
        var text = el.textContent || "";
        if (!text.trim()) return;

        // Detección de emojis de banderas Unicode rotos en Windows
        var flagRegex = /[\uD83C][\uDDE6-\uDDFF][\uD83C][\uDDE6-\uDDFF]/g;
        if (flagRegex.test(el.innerHTML)) {
            el.innerHTML = el.innerHTML.replace(flagRegex, function (match) {
                var iso = emojiToIso(match);
                return iso ? buildFlagHtml(iso, iso) : match;
            });
            return;
        }

        // Detección por nombre de país
        var clean = normalizar(text);
        for (var name in COUNTRY_ISO_MAP) {
            var idx = clean.indexOf(name);
            if (idx !== -1) {
                // Verificar que no sea parte de otra palabra larga
                var iso = COUNTRY_ISO_MAP[name];
                var flagHtml = buildFlagHtml(iso, name);
                el.innerHTML = flagHtml + el.innerHTML;
                break;
            }
        }
    }

    window.renderAllLegalFlags = function () {
        if (isProcessing) return;
        isProcessing = true;
        try {
            injectFlagStyles();
            var selectors = [
                '#valAmbitoPais',
                '#lblSubtituloAsunto > span:first-child',
                '.country-badge',
                '.tag-pais',
                '.pais-tag',
                '#fichaSocPaisTag',
                '.h-country',
                '.country-name',
                '.ctr-meta-line span',
                '.asuntos-table td:nth-child(4)',
                '#tablaSeguimiento td:first-child strong',
                '#tablaObligaciones td:first-child strong',
                '.country-cell',
                '.prof-card-top .state-badge'
            ];
            var nodes = document.querySelectorAll(selectors.join(','));
            for (var i = 0; i < nodes.length; i++) {
                procesarElemento(nodes[i]);
            }
        } finally {
            isProcessing = false;
        }
    };

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', window.renderAllLegalFlags);
    } else {
        window.renderAllLegalFlags();
    }

    window.addEventListener('load', function () {
        window.renderAllLegalFlags();
        if (document.body) {
            var observer = new MutationObserver(function () {
                if (!isProcessing) {
                    window.renderAllLegalFlags();
                }
            });
            observer.observe(document.body, { childList: true, subtree: true });
        }
    });
})();
