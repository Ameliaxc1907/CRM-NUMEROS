const fs = require('fs').promises;
const path = require('path');
const os = require('os');
const xml2js = require('xml2js');
const XmlCleaner = require('./XmlCleaner');

class XmlSaver {
    /**
     * Guardar XMLs organizados por tipo de comprobante
     * @param {Array} xmls - Array de strings XML
     * @param {Array} claves - Array de claves de acceso (mismo orden que xmls)
     * @param {string} ruc - RUC del receptor
     */
    static async saveByType(xmls, claves, ruc, options = {}) {
        // Crear carpeta con formato YYYY_M
        const now = new Date();
        let year = options.year || now.getFullYear();
        let month = options.month || now.getMonth() + 1; // 1-12

        // Detectar periodo real desde el primer XML válido (Solo si no se fuerza el directorio)
        if (!options.forceDirectory && claves && claves.length > 0) {
            // Intentar extraer de la primera clave válida
            const clave = claves[0];
            if (clave && clave.length === 49) {
                const m = parseInt(clave.substring(2, 4), 10);
                const y = parseInt(clave.substring(4, 8), 10);
                if (!isNaN(m) && !isNaN(y)) {
                    month = m;
                    year = y;
                    console.log(`[XmlSaver] 📅 Periodo ajustado a documento: ${month}/${year}`);
                }
            }
        }
        const monthStr = `${year}_${month}`;

        // Estructura: C:\sistemas\SRI_Descargas\[RUC]\[YEAR]\[YEAR_MONTH]
        const baseDir = options.customPath || path.join('C:\\sistemas\\SRI_Descargas', ruc, String(year), monthStr);

        // Mapeo de subcarpetas por tipo (Nomenclatura Sarah 104 Premium)
        const FOLDER_NAMES = {
            'Factura': 'FACTURAS_RECIBIDAS',
            'Nota de Crédito': 'NOTASDECREDITO_RECIBIDAS',
            'Nota de Débito': 'NOTASDEDEBITO_RECIBIDAS',
            'Comprobante de Retención': 'RETENCIONES_RECIBIDAS',
            'Liquidación de Compra': 'LIQUIDACIONES_RECIBIDAS'
        };
        console.log(`[XmlSaver] Guardando ${xmls.length} XMLs en ${baseDir}...`);

        // Estadísticas por tipo
        const stats = {
            'Factura': 0,
            'Nota de Crédito': 0,
            'Nota de Débito': 0,
            'Comprobante de Retención': 0,
            'Liquidación de Compra': 0,
            'Guía de Remisión': 0
        };

        // Cache de carpetas creadas para evitar llamadas repetidas a mkdir
        const createdFolders = new Set();

        // Guardar cada XML en su carpeta correspondiente
        let savedCount = 0;
        for (let i = 0; i < xmls.length; i++) {
            let xmlString = xmls[i];
            const claveAcceso = claves[i];

            try {
                // SANEAMIENTO PREVENTIVO (Sarah 104)
                xmlString = XmlCleaner.cleanXmlContent(xmlString);

                const parsedAuth = await xml2js.parseStringPromise(xmlString);
                let comprobanteXml = '';

                if (parsedAuth.autorizacion) {
                    comprobanteXml = parsedAuth.autorizacion.comprobante?.[0] || '';
                } else {
                    comprobanteXml = xmlString;
                }

                const parsed = await xml2js.parseStringPromise(comprobanteXml);

                // Determinar tipo de comprobante (REGLA SARAH 104: Prioridad a codDoc y Clave)
                let tipoComprobante = null;
                const rootDoc = parsed.factura || parsed.notaCredito || parsed.notaDebito || 
                              parsed.comprobanteRetencion || parsed.liquidacionCompra || parsed.guiaRemision;
                
                if (rootDoc && rootDoc.infoTributaria) {
                    const codDoc = rootDoc.infoTributaria[0]?.codDoc?.[0];
                    const map = {
                        '01': 'Factura',
                        '03': 'Liquidación de Compra',
                        '04': 'Nota de Crédito',
                        '05': 'Nota de Débito',
                        '07': 'Comprobante de Retención',
                        '06': 'Guía de Remisión'
                    };
                    if (codDoc && map[codDoc]) tipoComprobante = map[codDoc];
                }

                // Fallback si no hay codDoc (Detección por tag)
                if (!tipoComprobante) {
                    if (parsed.factura) tipoComprobante = 'Factura';
                    else if (parsed.notaCredito) tipoComprobante = 'Nota de Crédito';
                    else if (parsed.notaDebito) tipoComprobante = 'Nota de Débito';
                    else if (parsed.comprobanteRetencion) tipoComprobante = 'Comprobante de Retención';
                    else if (parsed.liquidacionCompra) tipoComprobante = 'Liquidación de Compra';
                    else if (parsed.guiaRemision) tipoComprobante = 'Guía de Remisión';
                }

                // Ignorar si no es un tipo soportado
                if (!tipoComprobante || !FOLDER_NAMES[tipoComprobante]) continue;

                // Detección de Modo EMITIDOS: Si el emisor es el RUC que estamos procesando
                let isEmitido = false;
                try {
                    const infoTributaria = rootDoc?.infoTributaria;
                    if (infoTributaria?.[0]?.ruc?.[0] === ruc) isEmitido = true;
                } catch(e) {}

                // Creación LAZY de la estructura: TIPO/XML/
                let typeFolderName = FOLDER_NAMES[tipoComprobante];
                if (isEmitido) {
                    const emitidoNames = {
                        'Factura': 'FACTURAS_EMITIDAS',
                        'Comprobante de Retención': 'RETENCIONES_EMITIDAS',
                        'Guía de Remisión': 'GUIASREMISION_EMITIDAS',
                        'Nota de Crédito': 'NOTASDECREDITO_EMITIDAS',
                        'Nota de Débito': 'NOTASDEDEBITO_EMITIDAS',
                        'Liquidación de Compra': 'LIQUIDACIONES_EMITIDAS'
                    };
                    typeFolderName = emitidoNames[tipoComprobante] || `${typeFolderName}_EMITIDAS`;
                }
                const xmlFolder = path.join(baseDir, typeFolderName, 'XML');
                const pdfFolder = path.join(baseDir, typeFolderName, 'PDF');

                if (!createdFolders.has(xmlFolder)) {
                    await fs.mkdir(xmlFolder, { recursive: true });
                    // NOTA: Se evita la creación temprana de la carpeta PDF para que no aparezca vacía si no se genera RIDE.
                    createdFolders.add(xmlFolder);
                }

                // Guardar XML en TIPO/XML/clave.xml
                const filePath = path.join(xmlFolder, `${claveAcceso}.xml`);

                try {
                    await fs.access(filePath);
                } catch (e) {
                    await fs.writeFile(filePath, xmlString, 'utf-8');
                    stats[tipoComprobante]++;
                    savedCount++;
                }


            } catch (error) {
                console.error(`[XmlSaver] Error guardando XML ${claveAcceso}:`, error.message);
            }
        }

        console.log(`[XmlSaver] ${savedCount} XMLs guardados en: ${baseDir}`);
        return { baseDir, stats };
    }
}

module.exports = XmlSaver;
