class TxtParser {
    /**
     * Extrae claves de acceso de un archivo TXT
     * Soporta dos formatos:
     * 1. Simple: Una clave por línea (49 dígitos)
     * 2. TSV: Archivo con columnas separadas por tabuladores (columna CLAVE_ACCESO)
     * 
     * @param {string} txtContent - Contenido del archivo TXT
     * @returns {string[]} - Array de claves de acceso únicas
     */
    static extractClaves(txtContent) {
        const lines = txtContent
            .split('\n')
            .map(line => line.trim())
            .filter(line => line.length > 0);
        
        if (lines.length === 0) {
            return [];
        }
        
        // Detectar si es formato TSV (tiene tabuladores y encabezado)
        const firstLine = lines[0];
        const isTSV = firstLine.includes('\t') && firstLine.toUpperCase().includes('CLAVE_ACCESO');
        
        let claves = [];
        
        if (isTSV) {
            console.log('[TxtParser] Formato detectado: TSV con columnas');
            claves = this.extractDataFromTSV(lines).map(d => d.clave);
        } else {
            console.log('[TxtParser] Formato detectado: Texto simple (una clave por línea)');
            claves = this.extractFromSimpleText(lines);
        }
        
        // Remover duplicados
        const uniqueClaves = [...new Set(claves)];
        console.log(`[TxtParser] Claves únicas encontradas: ${uniqueClaves.length}`);
        
        return uniqueClaves;
    }
    
    /**
     * Extrae claves de un archivo TSV con columnas, incluyendo RUCs asociados
     * @param {string[]} lines - Líneas del archivo
     * @returns {Object[]} - Array de objetos { clave, rucEmisor, rucReceptor }
     */
    static extractDataFromTSV(lines) {
        const headers = lines[0].split('\t').map(h => h.toUpperCase().trim());
        const claveIndex = headers.findIndex(h => h.includes('CLAVE_ACCESO'));
        const emisorIndex = headers.findIndex(h => h.includes('RUC_EMISOR') || h.includes('ID_EMISOR') || h.includes('RUC_EMITENTE'));
        const receptorIndex = headers.findIndex(h => h.includes('IDENTIFICACION_RECEPTOR') || h.includes('IDENTIFICACION_COMPRADOR') || h.includes('ID_RECEPTOR') || h.includes('IDENTIFICACION_SUJETO') || h.includes('ID_SUJETO') || h.includes('RUC_RECEPTOR'));
        
        if (claveIndex === -1) {
            console.warn('[TxtParser] No se encontró columna CLAVE_ACCESO en TSV');
            return [];
        }
        
        const data = [];
        
        for (let i = 1; i < lines.length; i++) {
            const columns = lines[i].split('\t');
            const clave = columns[claveIndex]?.trim();
            
            if (clave && this.isValidClave(clave)) {
                data.push({
                    clave,
                    rucEmisor: columns[emisorIndex]?.trim() || clave.substring(10, 23),
                    rucReceptor: columns[receptorIndex]?.trim() || null
                });
            }
        }
        
        return data;
    }

    /**
     * Extrae todas las claves y sus RUCs asociados si es posible
     * @param {string} txtContent 
     * @returns {Object[]}
     */
    static extractClavesWithRuc(txtContent) {
        const lines = txtContent
            .split('\n')
            .map(line => line.trim())
            .filter(line => line.length > 0);
            
        if (lines.length === 0) return [];
        
        const firstLine = lines[0];
        const isTSV = firstLine.includes('\t') && firstLine.toUpperCase().includes('CLAVE_ACCESO');
        
        if (isTSV) {
            return this.extractDataFromTSV(lines);
        } else {
            return this.extractFromSimpleText(lines).map(clave => ({
                clave,
                rucEmisor: clave.substring(10, 23),
                rucReceptor: null
            }));
        }
    }
    
    /**
     * Extrae claves de un archivo de texto simple
     * @param {string[]} lines - Líneas del archivo
     * @returns {string[]} - Array de claves
     */
    static extractFromSimpleText(lines) {
        return lines
            .filter(line => this.isValidClave(line))
            .map(line => line.replace(/\D/g, ''));
    }
    
    /**
     * Valida si una cadena es una clave de acceso válida (49 dígitos)
     * @param {string} text - Texto a validar
     * @returns {boolean}
     */
    static isValidClave(text) {
        const cleaned = text.replace(/\D/g, '');
        return cleaned.length === 49;
    }
}

module.exports = TxtParser;
