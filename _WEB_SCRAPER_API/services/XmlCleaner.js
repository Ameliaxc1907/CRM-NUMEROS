const fs = require('fs');

/**
 * XmlCleaner - Post-proceso para XMLs corruptos del SRI (Efecto Russian Doll)
 * BCR 2026: Basado en el estándar de Sarah 104 para limpieza quirúrgica.
 */
class XmlCleaner {
    
    /**
     * Limpia un archivo XML en disco
     * @param {string} xmlPath - Ruta al archivo XML
     */
    static async cleanXmlFile(xmlPath) {
        try {
            const xmlContent = await fs.promises.readFile(xmlPath, 'utf8');
            const cleaned = this.cleanXmlContent(xmlContent);
            
            if (cleaned !== xmlContent) {
                await fs.promises.writeFile(xmlPath, cleaned, 'utf8');
                return true;
            }
            return false;
        } catch (error) {
            console.error(`[XmlCleaner] Error limpiando archivo: ${error.message}`);
            return false;
        }
    }

    /**
     * Limpia el contenido XML (String)
     * Detecta y remueve inyecciones de XMLs completos dentro de campos de texto.
     */
    static cleanXmlContent(xmlContent) {
        if (!xmlContent) return xmlContent;

        // 1. Identificar sección <comprobante>
        const compRegex = /<comprobante>([\s\S]*?)<\/comprobante>/i;
        const compMatch = xmlContent.match(compRegex);
        
        if (!compMatch) {
            return this.surgicalClean(xmlContent);
        }

        let inner = compMatch[1];
        
        // 2. Manejar CDATA (Sarah 104: Solo el exterior)
        let wasWrapped = false;
        let innerTrimmed = inner.trim();
        if (innerTrimmed.startsWith('<![CDATA[') && innerTrimmed.endsWith(']]>')) {
            inner = innerTrimmed.substring(9, innerTrimmed.length - 3);
            wasWrapped = true;
        }

        // 3. Limpieza Quirúrgica
        const cleanedInner = this.surgicalClean(inner);

        // 4. Integridad Estructural (SoapService Fix)
        // Si el contenido empieza con '<', debe estar envuelto en CDATA o escapado.
        const shouldWrap = wasWrapped || cleanedInner.trim().startsWith('<');

        if (cleanedInner === inner && wasWrapped === shouldWrap) return xmlContent;

        const finalInner = shouldWrap ? `<![CDATA[${cleanedInner.trim()}]]>` : cleanedInner.trim();
        return xmlContent.replace(compRegex, `<comprobante>${finalInner}</comprobante>`);
    }

    /**
     * Extirpación quirúrgica de inyecciones Russian Doll
     */
    static surgicalClean(content) {
        let result = content;
        
        // Encontrar primer <?xml
        let firstXmlIdx = result.indexOf('<?xml');
        if (firstXmlIdx === -1) {
            firstXmlIdx = result.indexOf('&lt;?xml');
            if (firstXmlIdx === -1) return result;
        }

        // Buscar sub-declaraciones DESPUÉS de la primera
        let searchPos = firstXmlIdx + 8;
        let nextXmlIdx = this.findNextInjectionStart(result, searchPos);

        while (nextXmlIdx !== -1) {
            console.warn(`[XmlCleaner] 🔪 Inyección detectada en pos ${nextXmlIdx}`);

            const afterInjection = result.substring(nextXmlIdx);
            
            // Heurística de tag raíz
            const rootTagMatch = afterInjection.match(/<([a-z0-9:]+)\b[^>]*>/i);
            let rootTagName = null;
            if (rootTagMatch && !rootTagMatch[1].toLowerCase().startsWith('xml')) {
                rootTagName = rootTagMatch[1];
            }

            let foundEnd = false;
            let endOffset = 0;

            if (rootTagName) {
                const closingTag = `</${rootTagName}>`;
                const closingIdx = afterInjection.indexOf(closingTag);
                if (closingIdx !== -1) {
                    endOffset = closingIdx + closingTag.length;
                    foundEnd = true;
                }
            }

            if (!foundEnd) {
                const commonTags = ['factura', 'comprobanteRetencion', 'notaCredito', 'notaDebito', 'liquidacionCompra', 'comprobante', 'autorizacion', 'ds:Signature'];
                for (const tag of commonTags) {
                    const closingTag = `</${tag}>`;
                    const closingIdx = afterInjection.indexOf(closingTag);
                    if (closingIdx !== -1) {
                        endOffset = closingIdx + closingTag.length;
                        foundEnd = true;
                        break;
                    }
                }
            }

            if (foundEnd) {
                console.log(`[XmlCleaner] ✂️ Extirpando bloque hasta ${nextXmlIdx + endOffset}`);
                let tail = result.substring(nextXmlIdx + endOffset);
                if (tail.startsWith(']]>')) tail = tail.substring(3);
                result = result.substring(0, nextXmlIdx) + tail;
            } else {
                console.warn(`[XmlCleaner] ⚠️ No se encontró fin. Eliminando cabecera.`);
                const headerLen = result.startsWith('&lt;', nextXmlIdx) ? 8 : 5;
                result = result.substring(0, nextXmlIdx) + result.substring(nextXmlIdx + headerLen);
            }

            nextXmlIdx = this.findNextInjectionStart(result, nextXmlIdx);
        }

        return result;
    }

    static findNextInjectionStart(text, fromIdx) {
        const rawIdx = text.indexOf('<?xml', fromIdx);
        const escIdx = text.indexOf('&lt;?xml', fromIdx);
        if (rawIdx === -1) return escIdx;
        if (escIdx === -1) return rawIdx;
        return Math.min(rawIdx, escIdx);
    }
}

module.exports = XmlCleaner;
