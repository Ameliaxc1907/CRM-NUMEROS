const fs = require('fs');

class XmlSintetico {
    static generateXml(data, clave) {
        if (!data || !data.infoGral) return '';

        // Determinar tipo por clave (pos 8-10)
        const codDoc = clave.substring(8, 10);
        const t = {
            ambiente: clave[23],
            tipoEmision: clave[48],
            razonSocial: data.infoGral['Razón Social'] || data.infoGral['Nombre Comercial'] || 'EMISOR DESCONOCIDO',
            nombreComercial: data.infoGral['Nombre Comercial'] || data.infoGral['Razón Social'] || '',
            ruc: clave.substring(10, 23),
            claveAcceso: clave,
            codDoc: codDoc,
            estab: clave.substring(24, 27),
            ptoEmi: clave.substring(27, 30),
            secuencial: clave.substring(30, 39),
            dirMatriz: data.infoGral['Dirección Matriz'] || 'Dirección no disponible'
        };

        // BC: Cálculo robusto de Total Sin Impuestos combinando InfoGral y Tabla de Impuestos
        let totalSinImpStr = (data.infoGral['Total sin Impuestos'] || data.infoGral['Total Sin Impuestos'] || '0.00').replace(/[^0-9.-]/g, '');
        let totalSinImp = parseFloat(totalSinImpStr) || 0;

        if (totalSinImp === 0 && data.impuestos && data.impuestos.length > 0) {
            // Si el portal no dio el label, sumamos las bases de la tabla de totales
            // Recorremos la tabla buscando filas que digan "SUBTOTAL" o "BASE"
            totalSinImp = data.impuestos.reduce((acc, current) => {
                const label = XmlSintetico.getLabelFromRow(current).toUpperCase();
                // Incluir SUBTOTALES pero excluir filas de cálculo de impuestos finales o totales
                if ((label.includes('SUBTOTAL') || label.includes('BASE')) && !label.includes('IVA') && !label.includes('ICE') && !label.includes('TOTAL')) {
                    const valIdx = current.length - 1;
                    const val = parseFloat((current[valIdx] || '0').replace(/[^0-9.-]/g, '')) || 0;
                    return acc + val;
                }
                // Caso especial: SUBTOTAL IVA 15% (a veces incluye la palabra IVA)
                if (label.includes('SUBTOTAL') && (label.includes('IVA') || label.includes('0%') || label.includes('5%') || label.includes('8%') || label.includes('15%')) && !label.includes('VALOR') && !label.includes('MONTO')) {
                    // Si es una fila de "Subtotal IVA X%", tomamos el valor de la penúltima o última
                    const valIdx = current.length - 1;
                    const val = parseFloat((current[valIdx] || '0').replace(/[^0-9.-]/g, '')) || 0;
                    return acc + val;
                }
                return acc;
            }, 0);

            // Fallback alternativo: Si no se encontró subtotal y la tabla tiene >= 5 columnas (Totales por Impuesto),
            // sumamos las bases de esa tabla
            if (totalSinImp === 0) {
                let sumBasesImpuestos = 0;
                data.impuestos.forEach(row => {
                    if (row.length >= 5) {
                        const base = parseFloat((row[3] || '0').replace(/[^0-9.-]/g, '')) || 0;
                        sumBasesImpuestos += base;
                    }
                });
                if (sumBasesImpuestos > 0) {
                    totalSinImp = sumBasesImpuestos;
                }
            }
        }

        // Si sigue siendo 0 y tenemos Importe Total, aplicamos fallback inteligente
        const impTotalStr = (data.infoGral['Importe Total'] || data.infoGral['Total'] || '0.00').replace(/[^0-9.-]/g, '');
        const impTotal = parseFloat(impTotalStr) || 0;

        if (totalSinImp === 0 && impTotal > 0) {
            const ivaVal = parseFloat((data.infoGral['IVA'] || '0').replace(/[^0-9.-]/g, '')) || 0;
            if (ivaVal > 0) {
                // Si hay rastro de IVA 15% (aproximado)
                totalSinImp = impTotal - ivaVal;
            } else {
                totalSinImp = impTotal; // Asumimos 0% si no hay rastro de IVA
            }
        }

        const info = {
            fechaEmision: data.infoGral['Fecha Emisión'] || data.infoGral['Fecha de Emisión'] || '',
            dirEstablecimiento: data.infoGral['Dirección Establecimiento'] || t.dirMatriz,
            obligadoContabilidad: (data.infoGral['Obligado a Llevar Contabilidad'] || 'SI').toUpperCase(),
            tipoIdentificacionComprador: '04',
            // 2026-07-10 17:07 - Extracción de RUC y Razón Social en Liquidaciones y Retenciones
            // Se agregan alias que el SRI utiliza para Liquidaciones y Retenciones y evitar imprimir CONSUMIDOR FINAL / 9999999999999.
            razonSocialComprador: data.infoGral['Razón Social Comprador'] || data.infoGral['Razón Social Proveedor'] || data.infoGral['Razón Social Vendedor'] || data.infoGral['Razón Social de Sujeto Retenido'] || 'CONSUMIDOR FINAL',
            identificacionComprador: data.infoGral['Identificación Comprador'] || data.infoGral['Identificación Proveedor'] || data.infoGral['Identificación Vendedor'] || data.infoGral['Id de Sujeto Retenido'] || '9999999999999',
            totalSinImpuestos: totalSinImp.toFixed(2),
            totalDescuento: (data.infoGral['Total Descuento'] || '0.00').replace(/[^0-9.-]/g, ''),
            importeTotal: impTotal.toFixed(2)
        };

        let body = '';
        if (codDoc === '01') {
            body = this.buildFactura(t, info, data.detalles || [], data.impuestos || []);
        } else if (codDoc === '04') {
            body = this.buildNotaCredito(t, info, data.detalles || [], data.impuestos || [], data.infoGral || {});
        } else if (codDoc === '07') {
            body = this.buildRetencion(t, info, data.retenciones || data.impuestos || []);
        } else {
            // Fallback Genérico
            body = this.buildFactura(t, info, data.detalles || [], data.impuestos || []);
        }

        return `<?xml version="1.0" encoding="UTF-8"?>
<autorizacion>
    <estado>AUTORIZADO</estado>
    <numeroAutorizacion>${clave}</numeroAutorizacion>
    <fechaAutorizacion>${info.fechaEmision} 12:00:00</fechaAutorizacion>
    <comprobante><![CDATA[${body}]]></comprobante>
</autorizacion>`;
    }

    static getLabelFromRow(row) {
        if (!row || !Array.isArray(row)) return '';
        for (let i = 0; i < row.length; i++) {
            const val = String(row[i] || '').trim();
            if (val === '') continue;
            // Si contiene letras o porcentaje, o no es un número limpio, es la etiqueta (label)
            if (isNaN(val.replace(/[^0-9.-]/g, '')) || /[A-Z%]/i.test(val)) {
                return val;
            }
        }
        return String(row[0] || '');
    }

    static extractPercentage(label) {
        if (!label) return '';
        const match = label.match(/(\d+)/);
        return match ? match[1] : '';
    }

    static mapIvaCode(pctStr) {
        const p = parseFloat((pctStr || '0').replace(/[^0-9.]/g, ''));
        if (p === 0) return { code: '0', rate: '0.00' };
        if (p === 12) return { code: '2', rate: '12.00' };
        if (p === 14) return { code: '3', rate: '14.00' };
        if (p === 15) return { code: '4', rate: '15.00' };
        if (p === 5) return { code: '5', rate: '5.00' };
        if (p === 13) return { code: '10', rate: '13.00' };
        if (p === 8) return { code: '8', rate: '8.00' };
        // Si no es un % conocido, vemos si ya es el código
        if (pctStr === '0') return { code: '0', rate: '0.00' };
        if (pctStr === '2') return { code: '2', rate: '12.00' };
        if (pctStr === '4') return { code: '4', rate: '15.00' };
        return { code: '4', rate: '15.00' }; // Default actual
    }

    static escape(txt) {
        if (!txt) return '';
        // 2026-07-10 15:40 - Limpieza de caracteres corruptos (mojibake)
        // Convierte secuencias de UTF-8 interpretadas como Latin-1 de vuelta a caracteres válidos en español
        let cleaned = String(txt)
            .replace(/Ã‘/g, 'Ñ')
            .replace(/Ã±/g, 'ñ')
            .replace(/Ã¡/g, 'á')
            .replace(/Ã©/g, 'é')
            .replace(/Ã­/g, 'í')
            .replace(/Ã³/g, 'ó')
            .replace(/Ãº/g, 'ú')
            .replace(/Ã /g, 'Á')
            .replace(/Ã‰/g, 'É')
            .replace(/Ã /g, 'Í')
            .replace(/Ã“/g, 'Ó')
            .replace(/Ãš/g, 'Ú');

        return cleaned.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
    }

    static buildFactura(t, info, detalles, impuestos) {
        // Generar sección de Total Con Impuestos dinámicamente
        let totalImpuestosXmlArr = [];
        let sumaImpuestosExtraidos = 0;
        let sumaBasesGravadas = 0;

        if (impuestos && impuestos.length > 0) {
            impuestos.forEach(imp => {
                const label = XmlSintetico.getLabelFromRow(imp).toUpperCase();
                // Identificar si la fila es de un impuesto (IVA/ICE)
                const isTaxRow = (label.includes('IVA') || label.includes('ICE') || label.includes('15') || label.includes('5%') || label.includes('8%')) && !label.includes('SUBTOTAL');
                if (!isTaxRow) return;

                let pctStr = '';
                let valorStr = '0.00';
                let baseStr = '0.00';

                // Mapeo dinámico de columnas
                if (imp.length >= 5) {
                    pctStr = imp[2];
                    baseStr = imp[3];
                    valorStr = imp[4];
                } else {
                    pctStr = label;
                    valorStr = imp[imp.length - 1];
                    // Si no hay columna de base, intentamos buscarla en la tabla
                    const matchingSubtotal = impuestos.find(s => {
                        const sLabel = XmlSintetico.getLabelFromRow(s).toUpperCase();
                        if (!sLabel.includes('SUBTOTAL')) return false;
                        const pct1 = XmlSintetico.extractPercentage(label);
                        const pct2 = XmlSintetico.extractPercentage(sLabel);
                        return pct1 && pct2 ? pct1 === pct2 : sLabel.includes(label.replace('IVA', '').replace('ICE', '').trim());
                    });
                    if (matchingSubtotal) {
                        baseStr = matchingSubtotal[matchingSubtotal.length - 1];
                    } else {
                        // DEDUCCIÓN DE BASE: Si no hay fila de subtotal, deducimos la base del valor del impuesto
                        const codeData = this.mapIvaCode(pctStr);
                        const rate = parseFloat(codeData.rate) / 100;
                        const v = parseFloat((valorStr || '0').replace(/[^0-9.-]/g, '')) || 0;
                        baseStr = (rate > 0) ? (v / rate).toFixed(2) : '0.00';
                    }
                }

                const codeData = this.mapIvaCode(pctStr);
                const baseVal = parseFloat((baseStr || '0').replace(/[^0-9.-]/g, ''));
                const valorVal = parseFloat((valorStr || '0').replace(/[^0-9.-]/g, ''));

                if (codeData.code !== '0') {
                    sumaBasesGravadas += baseVal;
                    sumaImpuestosExtraidos += valorVal;
                }

                totalImpuestosXmlArr.push(`<totalImpuesto><codigo>${label.includes('IVA') || label.includes('%') ? '2' : '3'}</codigo><codigoPorcentaje>${codeData.code}</codigoPorcentaje><baseImponible>${baseVal.toFixed(2)}</baseImponible><valor>${valorVal.toFixed(2)}</valor></totalImpuesto>`);
            });
        }

        // HEALING & PARTITIONING:
        const totalSinImp = parseFloat(info.totalSinImpuestos);
        const impTotalNum = parseFloat(info.importeTotal);
        const totalEsperadoImpuestos = impTotalNum - totalSinImp;
        const gapImpuesto = totalEsperadoImpuestos - sumaImpuestosExtraidos;

        // 1. Si hay un gap de impuestos, lo agregamos (asumiendo 15%)
        if (gapImpuesto > 0.01) {
            const extraBase = gapImpuesto / 0.15;
            sumaBasesGravadas += extraBase;
            sumaImpuestosExtraidos += gapImpuesto;
            totalImpuestosXmlArr.push(`<totalImpuesto><codigo>2</codigo><codigoPorcentaje>4</codigoPorcentaje><baseImponible>${extraBase.toFixed(2)}</baseImponible><valor>${gapImpuesto.toFixed(2)}</valor></totalImpuesto>`);
        }

        // 2. Cálculo forzoso de la Base 0% (Lo que sobra del Total Sin Impuestos)
        const base0 = Math.max(0, totalSinImp - sumaBasesGravadas);
        // Agregamos o actualizamos la fila de tarifa 0 si realmente existe base o si ya existía en el portal
        const index0 = totalImpuestosXmlArr.findIndex(x => x.includes('<codigoPorcentaje>0</codigoPorcentaje>'));
        if (base0 > 0.009 || index0 !== -1) {
            const row0 = `<totalImpuesto><codigo>2</codigo><codigoPorcentaje>0</codigoPorcentaje><baseImponible>${base0.toFixed(2)}</baseImponible><valor>0.00</valor></totalImpuesto>`;
            if (index0 !== -1) totalImpuestosXmlArr[index0] = row0;
            else totalImpuestosXmlArr.push(row0);
        }

        const totalImpuestosXml = totalImpuestosXmlArr.join('');

        // Filtrar detalles válidos
        const validDetalles = detalles.filter(d => d.length >= 6 && d[3] && isNaN(d[3]));

        return `<?xml version="1.0" encoding="UTF-8"?>
<factura id="comprobante" version="1.1.0">
    <infoTributaria>
        <ambiente>${t.ambiente}</ambiente><tipoEmision>${t.tipoEmision}</tipoEmision>
        <razonSocial>${this.escape(t.razonSocial)}</razonSocial><nombreComercial>${this.escape(t.nombreComercial)}</nombreComercial>
        <ruc>${t.ruc}</ruc><claveAcceso>${t.claveAcceso}</claveAcceso><codDoc>${t.codDoc}</codDoc>
        <estab>${t.estab}</estab><ptoEmi>${t.ptoEmi}</ptoEmi><secuencial>${t.secuencial}</secuencial>
        <dirMatriz>${this.escape(t.dirMatriz)}</dirMatriz>
    </infoTributaria>
    <infoFactura>
        <fechaEmision>${info.fechaEmision}</fechaEmision><dirEstablecimiento>${this.escape(info.dirEstablecimiento)}</dirEstablecimiento>
        <obligadoContabilidad>${info.obligadoContabilidad}</obligadoContabilidad>
        <tipoIdentificacionComprador>${info.tipoIdentificacionComprador}</tipoIdentificacionComprador>
        <razonSocialComprador>${this.escape(info.razonSocialComprador)}</razonSocialComprador>
        <identificacionComprador>${info.identificacionComprador}</identificacionComprador>
        <totalSinImpuestos>${info.totalSinImpuestos}</totalSinImpuestos><totalDescuento>${info.totalDescuento}</totalDescuento>
        <totalConImpuestos>
            ${totalImpuestosXml}
        </totalConImpuestos>
        <propina>0.00</propina><importeTotal>${info.importeTotal}</importeTotal><moneda>DOLAR</moneda>
    </infoFactura>
    <detalles>
        ${validDetalles.length > 0 ? validDetalles.map(d => {
            const base = (parseFloat(d[7]) || parseFloat(d[5]) * parseFloat(d[4]) || 0).toFixed(2);
            // 2026-07-09: Deduce IVA real desde la cabecera para evitar inyectar 15% por defecto en liquidaciones con tarifa 0%.
            const tPagado = parseFloat(info.importeTotal) || 0;
            const tSubtotal = parseFloat(info.totalSinImpuestos) || 0;
            const esIvaCeroAbsoluto = Math.abs(tPagado - tSubtotal) < 0.05;

            let tarifaCalculada = 0; // FIX: El default debe ser 0 para evitar falsos 15%

            if (!esIvaCeroAbsoluto && tSubtotal > 0 && tPagado > tSubtotal) {
                const dif = tPagado - tSubtotal;
                const calc = Math.round((dif / tSubtotal) * 100);
                if ([5, 8, 12, 13, 14, 15].includes(calc)) tarifaCalculada = calc;
            }

            let itemTarifa = tarifaCalculada.toFixed(2);
            let itemCode = this.mapIvaCode(tarifaCalculada.toString()).code;

            if (esIvaCeroAbsoluto) {
                // Si la factura/liquidación entera probó matemáticamente tener 0% IVA,
                // ignoramos cualquier otro dato que traigan los detalles del SRI en el TXT.
                itemTarifa = '0.00';
                itemCode = '0';
            } else if (d.length >= 11) {
                const pct = d[9] || d[10];
                if (/[0-9]/.test(pct || '')) {
                    const p = parseFloat((pct || '').replace(/[^0-9.]/g, ''));
                    if (p === 0 || [5, 8, 12, 13, 14, 15].includes(p)) {
                        const mapped = this.mapIvaCode(pct);
                        itemCode = mapped.code;
                        itemTarifa = mapped.rate;
                    }
                }
            } else {
                if (impuestos && impuestos[0] && /[0-9]/.test(impuestos[0][2] || '')) {
                    const p = parseFloat((impuestos[0][2] || '').replace(/[^0-9.]/g, ''));
                    if (p === 0 || [5, 8, 12, 13, 14, 15].includes(p)) {
                        const mapped = this.mapIvaCode(impuestos[0][2]);
                        itemCode = mapped.code;
                        itemTarifa = mapped.rate;
                    }
                }
            }
            const valIva = (parseFloat(base) * (parseFloat(itemTarifa) / 100)).toFixed(2);
            return `
        <detalle>
            <codigoPrincipal>${this.escape(d[1])}</codigoPrincipal><descripcion>${this.escape(d[3])}</descripcion>
            <cantidad>${d[4]}</cantidad><precioUnitario>${d[5]}</precioUnitario><descuento>${d[6] || '0.00'}</descuento>
            <precioTotalSinImpuesto>${base}</precioTotalSinImpuesto>
            <impuestos><impuesto><codigo>2</codigo><codigoPorcentaje>${itemCode}</codigoPorcentaje><tarifa>${itemTarifa}</tarifa><baseImponible>${base}</baseImponible><valor>${valIva}</valor></impuesto></impuestos>
        </detalle>`;
        }).join('') : `
        <detalle>
            <codigoPrincipal>SERV</codigoPrincipal><descripcion>CONSUMO</descripcion><cantidad>1.00</cantidad>
            <precioUnitario>${info.totalSinImpuestos}</precioUnitario><descuento>0.00</descuento>
            <precioTotalSinImpuesto>${info.totalSinImpuestos}</precioTotalSinImpuesto>
            <impuestos><impuesto><codigo>2</codigo><codigoPorcentaje>${(parseFloat(info.importeTotal) === parseFloat(info.totalSinImpuestos)) ? '0' : '4'}</codigoPorcentaje><tarifa>${(parseFloat(info.importeTotal) === parseFloat(info.totalSinImpuestos)) ? '0.00' : '15.00'}</tarifa><baseImponible>${info.totalSinImpuestos}</baseImponible><valor>${(parseFloat(info.importeTotal) - parseFloat(info.totalSinImpuestos)).toFixed(2)}</valor></impuesto></impuestos>
        </detalle>`}
    </detalles>
</factura>`;
    }

    static buildNotaCredito(t, info, detalles, impuestos, infoGral) {
        const codDocMod = infoGral['Comprobante que se modifica']?.includes('FACTURA') ? '01' : '01';
        const numDocMod = infoGral['Número de comprobante que se modifica'] || '001-001-000000001';
        const fechaEmiMod = infoGral['Fecha de emisión del comprobante que se modifica'] || info.fechaEmision;
        const motivo = infoGral['Motivo de la modificación'] || 'DESCUENTO / DEVOLUCION';

        let ncIvaCode = (parseFloat(info.importeTotal) === parseFloat(info.totalSinImpuestos)) ? '0' : '4';
        if (impuestos && impuestos.length > 0) {
            const firstTax = impuestos.find(imp => {
                const label = XmlSintetico.getLabelFromRow(imp).toUpperCase();
                return (label.includes('IVA') || label.includes('15') || label.includes('5%') || label.includes('8%')) && !label.includes('SUBTOTAL');
            });
            if (firstTax) {
                const label = XmlSintetico.getLabelFromRow(firstTax);
                const pctStr = firstTax.length >= 5 ? firstTax[2] : label;
                ncIvaCode = this.mapIvaCode(pctStr).code;
            }
        }

        // Generar sección de Total Con Impuestos dinámicamente para NC
        let totalImpuestosXmlArr = [];
        let sumaImpuestosExtraidos = 0;
        let sumaBasesGravadas = 0;

        if (impuestos && impuestos.length > 0) {
            impuestos.forEach(imp => {
                const label = XmlSintetico.getLabelFromRow(imp).toUpperCase();
                const isTaxRow = (label.includes('IVA') || label.includes('ICE') || label.includes('15') || label.includes('5%') || label.includes('8%')) && !label.includes('SUBTOTAL');
                if (!isTaxRow) return;

                let pctStr = '';
                let valorStr = '0.00';
                let baseStr = '0.00';

                if (imp.length >= 5) {
                    pctStr = imp[2];
                    baseStr = imp[3];
                    valorStr = imp[4];
                } else {
                    pctStr = label;
                    valorStr = imp[imp.length - 1];
                    const matchingSubtotal = impuestos.find(s => {
                        const sLabel = XmlSintetico.getLabelFromRow(s).toUpperCase();
                        if (!sLabel.includes('SUBTOTAL')) return false;
                        const pct1 = XmlSintetico.extractPercentage(label);
                        const pct2 = XmlSintetico.extractPercentage(sLabel);
                        return pct1 && pct2 ? pct1 === pct2 : sLabel.includes(label.replace('IVA', '').replace('ICE', '').trim());
                    });
                    if (matchingSubtotal) {
                        baseStr = matchingSubtotal[matchingSubtotal.length - 1];
                    } else {
                        const codeData = this.mapIvaCode(pctStr);
                        const rate = parseFloat(codeData.rate) / 100;
                        const v = parseFloat((valorStr || '0').replace(/[^0-9.-]/g, '')) || 0;
                        baseStr = (rate > 0) ? (v / rate).toFixed(2) : '0.00';
                    }
                }

                const codeData = this.mapIvaCode(pctStr);
                const baseVal = parseFloat((baseStr || '0').replace(/[^0-9.-]/g, ''));
                const valorVal = parseFloat((valorStr || '0').replace(/[^0-9.-]/g, ''));

                if (codeData.code !== '0') {
                    sumaBasesGravadas += baseVal;
                    sumaImpuestosExtraidos += valorVal;
                }

                totalImpuestosXmlArr.push(`<totalImpuesto><codigo>${label.includes('IVA') || label.includes('%') ? '2' : '3'}</codigo><codigoPorcentaje>${codeData.code}</codigoPorcentaje><baseImponible>${baseVal.toFixed(2)}</baseImponible><valor>${valorVal.toFixed(2)}</valor></totalImpuesto>`);
            });
        }

        // HEALING & PARTITIONING FOR NC
        const totalSinImpNC = parseFloat(info.totalSinImpuestos);
        const impTotalNC = parseFloat(info.valorModificacion);
        const totalEsperadoImpNC = impTotalNC - totalSinImpNC;
        const gapNC = totalEsperadoImpNC - sumaImpuestosExtraidos;

        if (gapNC > 0.01) {
            const extraBase = gapNC / 0.15;
            sumaBasesGravadas += extraBase;
            sumaImpuestosExtraidos += gapNC;
            totalImpuestosXmlArr.push(`<totalImpuesto><codigo>2</codigo><codigoPorcentaje>4</codigoPorcentaje><baseImponible>${extraBase.toFixed(2)}</baseImponible><valor>${gapNC.toFixed(2)}</valor></totalImpuesto>`);
        }

        const base0 = Math.max(0, totalSinImpNC - sumaBasesGravadas);
        const index0 = totalImpuestosXmlArr.findIndex(x => x.includes('<codigoPorcentaje>0</codigoPorcentaje>'));
        if (base0 > 0.009 || index0 !== -1) {
            const row0 = `<totalImpuesto><codigo>2</codigo><codigoPorcentaje>0</codigoPorcentaje><baseImponible>${base0.toFixed(2)}</baseImponible><valor>0.00</valor></totalImpuesto>`;
            if (index0 !== -1) totalImpuestosXmlArr[index0] = row0;
            else totalImpuestosXmlArr.push(row0);
        }

        const totalImpuestosXml = totalImpuestosXmlArr.join('');

        return `<?xml version="1.0" encoding="UTF-8"?>
<notaCredito id="comprobante" version="1.0.0">
    <infoTributaria>
        <ambiente>${t.ambiente}</ambiente><tipoEmision>${t.tipoEmision}</tipoEmision>
        <razonSocial>${this.escape(t.razonSocial)}</razonSocial><nombreComercial>${this.escape(t.nombreComercial)}</nombreComercial>
        <ruc>${t.ruc}</ruc><claveAcceso>${t.claveAcceso}</claveAcceso><codDoc>04</codDoc>
        <estab>${t.estab}</estab><ptoEmi>${t.ptoEmi}</ptoEmi><secuencial>${t.secuencial}</secuencial>
        <dirMatriz>${this.escape(t.dirMatriz)}</dirMatriz>
    </infoTributaria>
    <infoNotaCredito>
        <fechaEmision>${info.fechaEmision}</fechaEmision><dirEstablecimiento>${this.escape(info.dirEstablecimiento)}</dirEstablecimiento>
        <obligadoContabilidad>${info.obligadoContabilidad}</obligadoContabilidad>
        <tipoIdentificacionComprador>${info.tipoIdentificacionComprador}</tipoIdentificacionComprador>
        <razonSocialComprador>${this.escape(info.razonSocialComprador)}</razonSocialComprador>
        <identificacionComprador>${info.identificacionComprador}</identificacionComprador>
        <codDocModificado>${codDocMod}</codDocModificado><numDocModificado>${numDocMod}</numDocModificado>
        <fechaEmisionDocSustento>${fechaEmiMod}</fechaEmisionDocSustento>
        <totalSinImpuestos>${info.totalSinImpuestos}</totalSinImpuestos><valorModificacion>${info.importeTotal}</valorModificacion>
        <moneda>DOLAR</moneda>
        <totalConImpuestos>
            ${totalImpuestosXml}
        </totalConImpuestos>
        <motivo>${this.escape(motivo)}</motivo>
    </infoNotaCredito>
    <detalles>
        ${detalles.length > 0 ? detalles.map(d => {
            const base = parseFloat(d[7] || '0').toFixed(2);
            const valIva = (parseFloat(base) * (ncIvaCode === '4' ? 0.15 : 0.00)).toFixed(2);
            return `
        <detalle>
            <codigoInterno>${this.escape(d[1])}</codigoInterno><descripcion>${this.escape(d[3])}</descripcion>
            <cantidad>${d[4]}</cantidad><precioUnitario>${d[5]}</precioUnitario><descuento>${d[6] || '0.00'}</descuento>
            <precioTotalSinImpuesto>${base}</precioTotalSinImpuesto>
            <impuestos><impuesto><codigo>2</codigo><codigoPorcentaje>${ncIvaCode}</codigoPorcentaje><tarifa>${ncIvaCode === '4' ? '15.00' : '0.00'}</tarifa><baseImponible>${base}</baseImponible><valor>${valIva}</valor></impuesto></impuestos>
        </detalle>`;
        }).join('') : `
        <detalle>
            <codigoInterno>SERV</codigoInterno><descripcion>DESCUENTO/DEVOLUCION</descripcion><cantidad>1.00</cantidad>
            <precioUnitario>${info.totalSinImpuestos}</precioUnitario><descuento>0.00</descuento>
            <precioTotalSinImpuesto>${info.totalSinImpuestos}</precioTotalSinImpuesto>
            <impuestos><impuesto><codigo>2</codigo><codigoPorcentaje>${ncIvaCode}</codigoPorcentaje><tarifa>${ncIvaCode === '4' ? '15.00' : '0.00'}</tarifa><baseImponible>${info.totalSinImpuestos}</baseImponible><valor>${(parseFloat(info.importeTotal) - parseFloat(info.totalSinImpuestos)).toFixed(2)}</valor></impuesto></impuestos>
        </detalle>`}
    </detalles>
</notaCredito>`;
    }

    static buildRetencion(t, info, imps) {
        return `<?xml version="1.0" encoding="UTF-8"?>
<comprobanteRetencion id="comprobante" version="1.0.0">
    <infoTributaria>
        <ambiente>${t.ambiente}</ambiente><tipoEmision>${t.tipoEmision}</tipoEmision>
        <razonSocial>${this.escape(t.razonSocial)}</razonSocial><ruc>${t.ruc}</ruc>
        <claveAcceso>${t.claveAcceso}</claveAcceso><codDoc>07</codDoc>
        <estab>${t.estab}</estab><ptoEmi>${t.ptoEmi}</ptoEmi><secuencial>${t.secuencial}</secuencial>
        <dirMatriz>${this.escape(t.dirMatriz)}</dirMatriz>
    </infoTributaria>
    <infoRetencion>
        <fechaEmision>${info.fechaEmision}</fechaEmision><obligadoContabilidad>${info.obligadoContabilidad}</obligadoContabilidad>
        <tipoIdentificacionSujetoRetenido>04</tipoIdentificacionSujetoRetenido>
        <razonSocialSujetoRetenido>${this.escape(info.razonSocialComprador)}</razonSocialSujetoRetenido>
        <identificacionSujetoRetenido>${info.identificacionComprador}</identificacionSujetoRetenido>
        <periodoFiscal>${info.fechaEmision.substring(3)}</periodoFiscal>
    </infoRetencion>
    <impuestos>
        ${imps.map(i => `
        <impuesto>
            <codigo>${String(i[0] || '').toUpperCase().includes('IVA') || String(i[1] || '').toUpperCase().includes('IVA') ? '2' : '1'}</codigo><codigoRetencion>${i[1] || '312'}</codigoRetencion>
            <baseImponible>${i[2]}</baseImponible><porcentajeRetener>${i[3]}</porcentajeRetener><valorRetenido>${i[4]}</valorRetenido>
            <codDocSustento>01</codDocSustento><numDocSustento>001001000000001</numDocSustento><fechaEmisionDocSustento>${info.fechaEmision}</fechaEmisionDocSustento>
        </impuesto>`).join('')}
    </impuestos>
</comprobanteRetencion>`;
    }
}

module.exports = XmlSintetico;
