const puppeteer = require('puppeteer');
const path = require('path');
const fs = require('fs').promises;
const xml2js = require('xml2js');
const RideTemplates = require('./RideTemplates');

class PdfService {
    constructor() {
        this.browser = null;
    }

    /**
     * Inicializar browser para renderizado
     */
    async init() {
        if (this.browser) return;

        this.browser = await puppeteer.launch({
            headless: true,
            args: ['--no-sandbox', '--disable-setuid-sandbox']
        });
    }

    /**
     * Cerrar browser
     */
    async destroy() {
        if (this.browser) {
            try {
                await this.browser.close();
            } catch (e) { }
            this.browser = null;
        }
    }

    /**
     * Generar PDF desde un XML del SRI
     */
    async generateRide(xmlString, outputPath) {
        await this.init();

        try {
            const data = await this.parseXmlForRide(xmlString);
            const html = this.getHtmlForType(data);

            return await this.generateFromHtml(html, outputPath);
        } catch (error) {
            console.error('[PdfService] Error generando RIDE:', error);
            throw error;
        }
    }

    /**
     * Generar PDF genérico desde HTML de forma robusta
     */
    async generateFromHtml(html, outputPath) {
        await this.init();
        
        let page = null;
        try {
            page = await this.browser.newPage();
            await page.setContent(html, { waitUntil: 'networkidle0', timeout: 30000 });

            // Generar PDF
            const pdfBuffer = await page.pdf({
                margin: { top: 0, bottom: 0, left: 0, right: 0 },
                format: 'A4',
                printBackground: true
            });

            // Crear carpeta de destino si no existe y guardar archivo final
            await fs.mkdir(path.dirname(outputPath), { recursive: true });
            await fs.writeFile(outputPath, pdfBuffer);

            return true;
        } catch (error) {
            console.error('[PdfService] Error crítico generando PDF:', error.message);
            throw error;
        } finally {
            if (page) {
                try {
                    await page.close();
                } catch (e) {}
            }
        }
    }

    /**
     * Mapear código de forma de pago a descripción oficial SRI
     */
    mapFormaPago(codigo) {
        const formas = {
            '01': 'SIN UTILIZACION DEL SISTEMA FINANCIERO',
            '15': 'COMPENSACIÓN DE DEUDAS',
            '16': 'TARJETA DE DÉBITO',
            '17': 'DINERO ELECTRÓNICO',
            '18': 'TARJETA PREPAGO',
            '19': 'TARJETA DE CRÉDITO',
            '20': 'OTROS CON UTILIZACION DEL SISTEMA FINANCIERO',
            '21': 'ENDOSO DE TÍTULOS'
        };
        return formas[codigo] || (codigo ? `OTRA CON UTILIZACION DEL SISTEMA FINANCIERO (${codigo})` : 'SIN UTILIZACION DEL SISTEMA FINANCIERO');
    }

    /**
     * Extraer datos necesarios del XML para la plantilla
     */
    async parseXmlForRide(xmlString) {
        const parser = new xml2js.Parser({
            explicitArray: false,
            ignoreAttrs: false,
            tagNameProcessors: [xml2js.processors.stripPrefix]
        });

        const parsed = await parser.parseStringPromise(xmlString);
        let auth = null;
        let cmp = null;

        // Detectar estructura de autorización
        if (parsed.autorizacion) {
            auth = parsed.autorizacion;
            const innerXml = auth.comprobante;
            cmp = await parser.parseStringPromise(innerXml);
        } else {
            cmp = parsed;
        }

        // Determinar tipo de comprobante y nodo raíz
        const types = {
            'factura': 'Factura',
            'comprobanteRetencion': 'Retencion',
            'notaCredito': 'NotaCredito',
            'notaDebito': 'NotaDebito',
            'liquidacionCompra': 'Factura' // Mismo formato que factura
        };

        let type = null;
        let root = null;
        let labelComprobante = 'FACTURA';

        for (const [node, label] of Object.entries(types)) {
            if (cmp[node]) {
                type = label;
                root = cmp[node];
                if (node === 'liquidacionCompra') {
                    labelComprobante = 'LIQUIDACIÓN DE COMPRA';
                } else if (node === 'notaCredito') {
                    labelComprobante = 'NOTA DE CRÉDITO';
                } else if (node === 'notaDebito') {
                    labelComprobante = 'NOTA DE DÉBITO';
                } else if (node === 'comprobanteRetencion') {
                    labelComprobante = 'COMPROBANTE DE RETENCIÓN';
                }
                break;
            }
        }

        if (!root) throw new Error('Tipo de comprobante no soportado para PDF');

        const infoTributaria = root.infoTributaria;
        const infoCmp = root[`info${type}`] || root[`infoCompRetencion`] || root[`infoNotaCredito`] || root[`infoNotaDebito`];

        // Mapeo básico común
        const data = {
            type,
            emisor: {
                razonSocial: infoTributaria.razonSocial,
                ruc: infoTributaria.ruc,
                dirMatriz: infoTributaria.dirMatriz,
                dirEstablecimiento: infoTributaria.estab,
                contribuyenteEspecial: infoCmp.contribuyenteEspecial,
                obligadoContabilidad: infoCmp.obligadoContabilidad,
                agenteRetencion: null,
                regimen: null
            },
            receptor: {
                razonSocial: infoCmp.razonSocialComprador || infoCmp.razonSocialSujetoRetenido || infoCmp.razonSocialReceptor,
                identificacion: infoCmp.identificacionComprador || infoCmp.identificacionSujetoRetenido || infoCmp.identificacionReceptor,
                direccion: ''
            },
            info: {
                titulo: labelComprobante,
                serie: `${infoTributaria.estab}-${infoTributaria.ptoEmi}-${infoTributaria.secuencial}`,
                autorizacion: auth?.numeroAutorizacion || infoTributaria.claveAcceso,
                fechaAutorizacion: '', // Se calculará abajo
                ambiente: infoTributaria.ambiente === '1' ? 'PRUEBAS' : 'PRODUCCIÓN',
                tipoEmision: infoTributaria.tipoEmision === '1' ? 'NORMAL' : 'CONTINGENCIA',
                claveAcceso: infoTributaria.claveAcceso,
                fechaEmision: infoCmp.fechaEmision
            },
            detalles: [],
            totales: [],
            infoAdicional: {}
        };

        // Procesar Fecha de Autorización
        if (auth?.fechaAutorizacion) {
            const raw = auth.fechaAutorizacion;
            if (raw.includes('T')) {
                try {
                    const [datePart, timePart] = raw.split('T');
                    const [y, m, d] = datePart.split('-');
                    const fullTime = timePart.split('.')[0];
                    const [h, min, s] = fullTime.split(':');
                    data.info.fechaAutorizacion = `${d}/${m}/${y} ${h}:${min}:${s}`;
                } catch (e) {
                    data.info.fechaAutorizacion = raw;
                }
            } else {
                data.info.fechaAutorizacion = raw;
            }
        } else {
            // FALLBACK: Si no hay fecha de autorización, intentar extraer el SigningTime de la Firma
            try {
                const signature = root.Signature;
                if (signature) {
                    const objects = Array.isArray(signature.Object) ? signature.Object : [signature.Object];
                    const qualProp = objects.find(obj => obj.QualifyingProperties)?.QualifyingProperties;
                    const signTime = qualProp?.SignedProperties?.SignedSignatureProperties?.SigningTime;

                    if (signTime && typeof signTime === 'string' && signTime.includes('T')) {
                        const [datePart, timePart] = signTime.split('T');
                        const [y, m, d] = datePart.split('-');
                        const fullTime = timePart.split('.')[0];
                        const [h, min, s] = fullTime.split(':');
                        data.info.fechaAutorizacion = `${d}/${m}/${y} ${h}:${min}:${s}`;
                    }
                }
            } catch (e) { }
        }

        // Extraer info adicional limpia (Sarah 104 Standard: soporte para atributos nombre)
        if (root.infoAdicional && root.infoAdicional.campoAdicional) {
            const campos = Array.isArray(root.infoAdicional.campoAdicional) ? root.infoAdicional.campoAdicional : [root.infoAdicional.campoAdicional];
            campos.forEach(c => {
                // Si ignoreAttrs: false, el nombre está en c.$['nombre']
                const nombre = c.$?.nombre || c.nombre || '';
                const valor = c._ || (typeof c === 'string' ? c : '');

                if (nombre && valor && typeof valor === 'string' && valor.toLowerCase() !== 'undefined') {
                    data.infoAdicional[nombre] = valor;

                    // Mapear campos especiales durante la lectura
                    const nomLower = nombre.toLowerCase();
                    if (nomLower.includes('dirección') || nomLower.includes('direccion')) {
                        data.receptor.direccion = valor;
                    }
                    if (nomLower.includes('agente de retención') || nomLower.includes('agente de retencion')) {
                        data.emisor.agenteRetencion = valor;
                    }
                    if (nomLower.includes('régimen') || nomLower.includes('regimen')) {
                        data.emisor.regimen = valor;
                    }
                }
            });
        }

        // Lógica específica por tipo
        if (type === 'Factura') {
            const dets = Array.isArray(root.detalles.detalle) ? root.detalles.detalle : [root.detalles.detalle];
            data.detalles = dets.map(d => ({
                codigoPrincipal: d.codigoPrincipal,
                cantidad: d.cantidad,
                descripcion: d.descripcion,
                detalleAdicional: Array.isArray(d.detallesAdicionales?.detAdicional) ? d.detallesAdicionales.detAdicional.map(da => da.valor).join(', ') : (d.detallesAdicionales?.detAdicional?.valor || ''),
                precioUnitario: d.precioUnitario,
                descuento: d.descuento || '0.00',
                precioTotalSinImpuesto: d.precioTotalSinImpuesto
            }));

            // Totales factura con labels dinámicas
            const totalImp = root.infoFactura.totalConImpuestos.totalImpuesto;
            const imps = Array.isArray(totalImp) ? totalImp : [totalImp];

            data.totales = [
                { label: 'SUBTOTAL 15%', valor: imps.find(i => i.codigoPorcentaje === '4')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 12%', valor: imps.find(i => i.codigoPorcentaje === '2')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 8%', valor: imps.find(i => i.codigoPorcentaje === '8')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 5%', valor: imps.find(i => i.codigoPorcentaje === '5')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 0%', valor: imps.find(i => i.codigoPorcentaje === '0')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL NO OBJETO DE IVA', valor: imps.find(i => i.codigoPorcentaje === '6')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL EXENTO DE IVA', valor: imps.find(i => i.codigoPorcentaje === '7')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL SIN IMPUESTOS', valor: root.infoFactura.totalSinImpuestos },
                { label: 'TOTAL DESCUENTO', valor: root.infoFactura.totalDescuento || '0.00' },
                { label: 'ICE', valor: imps.find(i => i.codigo === '3')?.valor || '0.00' },
                { label: 'IVA 15%', valor: imps.find(i => i.codigoPorcentaje === '4')?.valor || '0.00' },
                { label: 'IVA 12%', valor: imps.find(i => i.codigoPorcentaje === '2')?.valor || '0.00' },
                { label: 'IVA 8%', valor: imps.find(i => i.codigoPorcentaje === '8')?.valor || '0.00' },
                { label: 'IVA 5%', valor: imps.find(i => i.codigoPorcentaje === '5')?.valor || '0.00' },
                { label: 'IRBPN', valor: imps.find(i => i.codigo === '5')?.valor || '0.00' },
                { label: 'PROPINA', valor: root.infoFactura.propina || '0.00' },
                { label: 'VALOR TOTAL', valor: root.infoFactura.importeTotal }
            ].filter(t => parseFloat(t.valor) !== 0 || t.label === 'VALOR TOTAL' || t.label === 'SUBTOTAL SIN IMPUESTOS');

            const codigoPago = root.infoFactura.pagos?.pago?.formaPago || '01';
            data.info.formaPago = this.mapFormaPago(codigoPago);
        }
        else if (type === 'Retencion') {
            const detalles = [];
            const helperSustento = (cod) => {
                const map = { '01': 'FACTURA', '02': 'NOTA DE VENTA', '03': 'LIQ. COMPRA', '04': 'NOTA DE CRÉDITO', '05': 'NOTA DE DÉBITO', '07': 'COMP. RETENCIÓN' };
                return map[cod] || cod;
            };
            const helperImpuesto = (cod) => {
                const map = { '1': 'RENTA', '2': 'IVA', '3': 'ICE', '5': 'IRBPN', '6': 'ISD' };
                return map[cod] || cod;
            };

            if (root.impuestos?.impuesto) {
                // Estructura antigua (impuestos directos)
                const imps = Array.isArray(root.impuestos.impuesto) ? root.impuestos.impuesto : [root.impuestos.impuesto];
                imps.forEach(i => {
                    let num = i.numDocSustento || '';
                    if (num.length === 15) {
                        num = `${num.substring(0, 3)}-${num.substring(3, 6)}-${num.substring(6)}`;
                    }
                    detalles.push({
                        comprobante: helperSustento(i.codDocSustento),
                        numero: num,
                        fechaEmision: i.fechaEmisionDocSustento,
                        ejercicioFiscal: i.periodoFiscal || i.fechaEmisionDocSustento?.split('/')?.slice(1)?.join('/') || '',
                        baseImponible: i.baseImponible,
                        impuesto: helperImpuesto(i.codigo),
                        porcentajeRetener: i.porcentajeRetener,
                        valorRetenido: i.valorRetenido
                    });
                });
            } else if (root.docsSustento?.docSustento) {
                // Estructura nueva (docsSustento)
                const docs = Array.isArray(root.docsSustento.docSustento) ? root.docsSustento.docSustento : [root.docsSustento.docSustento];
                docs.forEach(doc => {
                    let num = doc.numDocSustento || '';
                    if (num.length === 15) {
                        num = `${num.substring(0, 3)}-${num.substring(3, 6)}-${num.substring(6)}`;
                    }

                    const rets = doc.retenciones?.retencion;
                    const retsArray = Array.isArray(rets) ? rets : [rets];

                    retsArray.forEach(r => {
                        detalles.push({
                            comprobante: helperSustento(doc.codDocSustento),
                            numero: num,
                            fechaEmision: doc.fechaEmisionDocSustento,
                            ejercicioFiscal: r.periodoFiscal || doc.periodoFiscal || doc.fechaEmisionDocSustento?.split('/')?.slice(1)?.join('/') || '',
                            baseImponible: r.baseImponible,
                            impuesto: helperImpuesto(r.codigo),
                            porcentajeRetener: r.porcentajeRetener,
                            valorRetenido: r.valorRetenido
                        });
                    });
                });
            }

            data.detalles = detalles;

            data.totales = {
                total: detalles.reduce((acc, current) => acc + parseFloat(current.valorRetenido || 0), 0).toFixed(2)
            };
        }
        else if (type === 'NotaCredito') {
            const dets = Array.isArray(root.detalles.detalle) ? root.detalles.detalle : [root.detalles.detalle];
            data.detalles = dets.map(d => ({
                codigo: d.codigoInterno,
                cantidad: d.cantidad,
                descripcion: d.descripcion,
                precioUnitario: d.precioUnitario,
                precioTotal: d.precioTotalSinImpuesto
            }));

            data.info.comprobanteModifica = root.infoNotaCredito.codDocModificado === '01' ? 'FACTURA' : 'COMPROBANTE';
            data.info.numDocModifica = root.infoNotaCredito.numDocModificado;
            data.info.fechaModifica = root.infoNotaCredito.fechaEmisionDocSustento;
            data.info.motivo = root.infoNotaCredito.motivo;

            const totalImp = root.infoNotaCredito.totalConImpuestos.totalImpuesto;
            const imps = Array.isArray(totalImp) ? totalImp : [totalImp];

            data.totales = [
                { label: 'SUBTOTAL 15%', valor: imps.find(i => i.codigoPorcentaje === '4')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 12%', valor: imps.find(i => i.codigoPorcentaje === '2')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 8%', valor: imps.find(i => i.codigoPorcentaje === '8')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 5%', valor: imps.find(i => i.codigoPorcentaje === '5')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 0%', valor: imps.find(i => i.codigoPorcentaje === '0')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL SIN IMPUESTOS', valor: root.infoNotaCredito.totalSinImpuestos },
                { label: 'IVA 15%', valor: imps.find(i => i.codigoPorcentaje === '4')?.valor || '0.00' },
                { label: 'IVA 12%', valor: imps.find(i => i.codigoPorcentaje === '2')?.valor || '0.00' },
                { label: 'IVA 8%', valor: imps.find(i => i.codigoPorcentaje === '8')?.valor || '0.00' },
                { label: 'IVA 5%', valor: imps.find(i => i.codigoPorcentaje === '5')?.valor || '0.00' },
                { label: 'VALOR TOTAL', valor: root.infoNotaCredito.valorModificacion }
            ].filter(t => parseFloat(t.valor) !== 0 || t.label === 'VALOR TOTAL' || t.label === 'SUBTOTAL SIN IMPUESTOS');
        }
        else if (type === 'NotaDebito') {
            const motivos = Array.isArray(root.motivos.motivo) ? root.motivos.motivo : [root.motivos.motivo];
            data.detalles = motivos.map(m => ({
                motivo: m.razon,
                valor: m.valor
            }));

            data.info.comprobanteModifica = root.infoNotaDebito.codDocModificado === '01' ? 'FACTURA' : 'COMPROBANTE';
            data.info.numDocModifica = root.infoNotaDebito.numDocModificado;
            data.info.fechaModifica = root.infoNotaDebito.fechaEmisionDocSustento;

            const totalImp = root.infoNotaDebito.impuestos.impuesto;
            const imps = Array.isArray(totalImp) ? totalImp : [totalImp];

            data.totales = [
                { label: 'SUBTOTAL 15%', valor: imps.find(i => i.codigoPorcentaje === '4')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 12%', valor: imps.find(i => i.codigoPorcentaje === '2')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 8%', valor: imps.find(i => i.codigoPorcentaje === '8')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 5%', valor: imps.find(i => i.codigoPorcentaje === '5')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL 0%', valor: imps.find(i => i.codigoPorcentaje === '0')?.baseImponible || '0.00' },
                { label: 'SUBTOTAL SIN IMPUESTOS', valor: root.infoNotaDebito.totalSinImpuestos },
                { label: 'IVA 15%', valor: imps.find(i => i.codigoPorcentaje === '4')?.valor || '0.00' },
                { label: 'IVA 12%', valor: imps.find(i => i.codigoPorcentaje === '2')?.valor || '0.00' },
                { label: 'IVA 8%', valor: imps.find(i => i.codigoPorcentaje === '8')?.valor || '0.00' },
                { label: 'IVA 5%', valor: imps.find(i => i.codigoPorcentaje === '5')?.valor || '0.00' },
                { label: 'VALOR TOTAL', valor: root.infoNotaDebito.valorTotal }
            ].filter(t => parseFloat(t.valor) !== 0 || t.label === 'VALOR TOTAL' || t.label === 'SUBTOTAL SIN IMPUESTOS');
        }

        return data;
    }

    getHtmlForType(data) {
        switch (data.type) {
            case 'Factura': return RideTemplates.getInvoiceTemplate(data);
            case 'Retencion': return RideTemplates.getRetencionTemplate(data);
            case 'NotaCredito': return RideTemplates.getNotaCreditoTemplate(data);
            case 'NotaDebito': return RideTemplates.getNotaDebitoTemplate(data);
            default: return `<h1>Tipo desconocido: ${data.type}</h1>`;
        }
    }
}

module.exports = new PdfService();
