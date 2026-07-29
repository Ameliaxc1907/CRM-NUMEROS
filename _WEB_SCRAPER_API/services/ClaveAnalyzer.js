class ClaveAnalyzer {
    /**
     * Extraer fecha de emisión desde la clave de acceso
     * Formato: DDMMYYYY en posiciones 0-7
     */
    static getEmissionDate(claveAcceso) {
        if (!claveAcceso || claveAcceso.length !== 49) {
            return null;
        }
        
        const day = claveAcceso.substring(0, 2);
        const month = claveAcceso.substring(2, 4);
        const year = claveAcceso.substring(4, 8);
        
        try {
            return new Date(parseInt(year), parseInt(month) - 1, parseInt(day));
        } catch {
            return null;
        }
    }
    
    /**
     * Validar si una clave está dentro del período de descarga permitido por el SRI
     * 
     * REGLAS DEL SRI:
     * - Días 1-7 del mes: Se puede descargar mes actual + mes anterior completo
     * - Días 8-31 del mes: Solo últimos 30 días
     * 
     * @param {string} claveAcceso - Clave de acceso de 49 dígitos
     * @param {number} days - Días máximos (por defecto 30, usado solo después del día 7)
     * @returns {boolean} - true si está dentro del período permitido
     */
    static isWithinDays(claveAcceso, days = 30) {
        const emissionDate = this.getEmissionDate(claveAcceso);
        if (!emissionDate || isNaN(emissionDate.getTime())) {
            return false;
        }
        
        const now = new Date();
        const currentDay = now.getDate();
        
        // Normalizar fechas a medianoche para comparación exacta
        const normalizedEmission = new Date(emissionDate.getFullYear(), emissionDate.getMonth(), emissionDate.getDate());
        const normalizedNow = new Date(now.getFullYear(), now.getMonth(), now.getDate());
        
        // REGLA SRI ESTRICTA (Sarah 104):
        // 1. Días 1-7 del mes: Se permite mes actual + mes anterior completo
        if (currentDay <= 7) {
            const firstDayOfPreviousMonth = new Date(now.getFullYear(), now.getMonth() - 1, 1);
            if (normalizedEmission >= firstDayOfPreviousMonth) {
                return normalizedEmission <= normalizedNow;
            }
        }
        
        // 2. Días 8-31 del mes o documentos muy antiguos: 
        // Solo permite el mes ACTUAL lo que sea reciente
        const firstDayOfCurrentMonth = new Date(now.getFullYear(), now.getMonth(), 1);
        if (normalizedEmission >= firstDayOfCurrentMonth) {
            return normalizedEmission <= normalizedNow;
        }
        
        // 3. Documentos fuera de rango (SRI no permite descargar anteriores a 30 días si pasó día 7)
        return false;
    }

    /**
     * Analizar tipo de comprobante desde la clave de acceso
     * La clave tiene 49 dígitos, el código del documento está en las posiciones 8-9
     */
    static getDocumentType(claveAcceso) {
        if (!claveAcceso || claveAcceso.length !== 49) {
            return 'Desconocido';
        }
        
        // Extraer código de documento (posiciones 8-9, índice 8-9)
        const codDoc = claveAcceso.substring(8, 10);
        
        const tipos = {
            '01': 'Factura',
            '03': 'Liquidación de Compra',
            '04': 'Nota de Crédito',
            '05': 'Nota de Débito',
            '06': 'Guía de Remisión',
            '07': 'Comprobante de Retención'
        };
        
        return tipos[codDoc] || 'Desconocido';
    }
    
    static getMonthName(monthNumber) {
        const months = [
            'ENERO', 'FEBRERO', 'MARZO', 'ABRIL', 'MAYO', 'JUNIO',
            'JULIO', 'AGOSTO', 'SEPTIEMBRE', 'OCTUBRE', 'NOVIEMBRE', 'DICIEMBRE'
        ];
        return months[parseInt(monthNumber) - 1] || 'DESCONOCIDO';
    }

    /**
     * Analizar estadísticas de un array de claves
     */
    static analyzeClaves(claves, validateDays = null, existingKeys = new Set()) {
        const stats = {
            'Factura': { new: 0, duplicate: 0 },
            'Liquidación de Compra': { new: 0, duplicate: 0 },
            'Nota de Crédito': { new: 0, duplicate: 0 },
            'Nota de Débito': { new: 0, duplicate: 0 },
            'Guía de Remisión': { new: 0, duplicate: 0 },
            'Comprobante de Retención': { new: 0, duplicate: 0 },
            'Desconocido': { new: 0, duplicate: 0 }
        };
        
        const expiredStats = {
            'Factura': 0,
            'Liquidación de Compra': 0,
            'Nota de Crédito': 0,
            'Nota de Débito': 0,
            'Guía de Remisión': 0,
            'Comprobante de Retención': 0,
            'Desconocido': 0
        };
        
        const monthStats = {}; // Estadísticas por mes documentos VÁLIDOS
        const expiredMonthStats = {}; // Estadísticas por mes documentos EXCLUIDOS
        const validClaves = [];
        const expiredClaves = [];
        const historicalClaves = []; // Claves que podrían fallar en SOAP por antigüedad
        
        const now = new Date();
        const currentDay = now.getDate();
        const gracePeriodActive = currentDay <= 7;
        
        for (const clave of claves) {
            const emissionDate = this.getEmissionDate(clave);
            const tipo = this.getDocumentType(clave);
            const codDoc = clave.substring(8, 10);

            // EXCLUSIÓN: Las Guías de Remisión (06) no sirven para la declaración
            if (codDoc === '06') continue;
            
            // 1. Extraer metadata básica
            const normalizedEmission = emissionDate ? new Date(emissionDate.getFullYear(), emissionDate.getMonth(), emissionDate.getDate()) : null;
            const firstDayOfCurrentMonth = new Date(now.getFullYear(), now.getMonth(), 1);

            // DETECTAR HISTÓRICOS (Regla Estricta Sarah 104)
            // Se debe hacer antes de cualquier continue para que totalHistorical sea correcto en la alerta
            if (normalizedEmission) {
                if (normalizedEmission < firstDayOfCurrentMonth) {
                    if (currentDay > 7) {
                        historicalClaves.push(clave);
                    } else {
                        const firstDayOfPreviousMonth = new Date(now.getFullYear(), now.getMonth() - 1, 1);
                        if (normalizedEmission < firstDayOfPreviousMonth) {
                            historicalClaves.push(clave);
                        }
                    }
                }
                
                // Actualizar estadísticas de meses (para evitar el "MES: DESCONOCIDO")
                const monthKey = `${emissionDate.getFullYear()}-${String(emissionDate.getMonth() + 1).padStart(2, '0')}`;
                monthStats[monthKey] = (monthStats[monthKey] || 0) + 1;
            }

            // 2. Validar rango permitido (SRI / SOAP)
            if (validateDays !== null) {
                if (!this.isWithinDays(clave, validateDays)) {
                    expiredClaves.push(clave);
                    expiredStats[tipo]++;
                    if (normalizedEmission) {
                        const monthKey = `${emissionDate.getFullYear()}-${String(emissionDate.getMonth() + 1).padStart(2, '0')}`;
                        expiredMonthStats[monthKey] = (expiredMonthStats[monthKey] || 0) + 1;
                    }
                    continue;
                }
            }

            if (existingKeys.has(clave)) {
                if (stats[tipo]) stats[tipo].duplicate++;
                continue; // No contar como válida para descarga
            }

            validClaves.push(clave);
            if (stats[tipo] !== undefined) {
                stats[tipo].new++;
            }
        }

        // Obtener el mes dominante
        let dominantMonth = 'DESCONOCIDO';
        let maxCount = 0;
        for (const [m, count] of Object.entries(monthStats)) {
            if (count > maxCount) {
                maxCount = count;
                const [y, mm] = m.split('-');
                dominantMonth = `${this.getMonthName(mm)} ${y}`;
            }
        }
        
        return {
            stats,
            expiredStats,
            monthStats,
            expiredMonthStats,
            dominantMonth,
            validClaves,
            expiredClaves,
            historicalClaves,
            totalValid: validClaves.length,
            totalExpired: expiredClaves.length,
            totalHistorical: historicalClaves.length,
            gracePeriodActive,
            currentDate: now.toISOString().split('T')[0]
        };
    }
    /**
     * Compara dos RUCs permitiendo coincidencia parcial (10 vs 13 dígitos) (BCR)
     */
    static checkRucsMatch(rucA, rucB) {
        if (!rucA || !rucB) return false;
        
        // Normalización: Solo espacios (Manteniendo ceros iniciales para provincias 01-09)
        const a = String(rucA).trim();
        const b = String(rucB).trim();
        
        if (a === b) return true;
        
        // Caso 10 vs 13: Si los primeros 10 coinciden con integridad total
        if (a.length >= 10 && b.length >= 10) {
            return a.substring(0, 10) === b.substring(0, 10);
        }
        
        return false;
    }
}

module.exports = ClaveAnalyzer;
