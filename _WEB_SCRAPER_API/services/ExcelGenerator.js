const ExcelJS = require('exceljs');
const fs = require('fs');
const path = require('path');
const xml2js = require('xml2js');

class ExcelGenerator {
    static async mergeOrCreate(targetPathOrDir, ruc, processedClaves, newClaves, xmlFiles, year, month) {
        try {
            const safeRuc = ruc || 'SRI';
            const safeYear = parseInt(year) || new Date().getFullYear();
            const safeMonth = month || (new Date().getMonth() + 1);

            let baseDir = typeof targetPathOrDir === 'string' ? targetPathOrDir : path.join('C:\\sistemas\\SRI_Descargas', safeRuc, String(safeYear), `${safeYear}_${safeMonth}`);
            if (!fs.existsSync(baseDir)) {
                try { fs.mkdirSync(baseDir, { recursive: true }); } catch (e) {}
            }

            let excelPath = typeof targetPathOrDir === 'string' && targetPathOrDir.endsWith('.xlsx')
                ? targetPathOrDir
                : path.join(baseDir, `Reporte_SRI_${safeRuc}_${safeYear}_${safeMonth}.xlsx`);

            const workbook = new ExcelJS.Workbook();
            let worksheet = workbook.addWorksheet('Reporte SRI');

            worksheet.addRow([
                'RUC / Identificación',
                'Razon Social',
                'Tipo Comprobante',
                'Serie / Número',
                'Clave de Acceso',
                'Fecha Emisión',
                'Fecha Autorización',
                'Importe Total'
            ]);

            const parser = new xml2js.Parser({ explicitArray: false });
            const list = Array.isArray(xmlFiles) ? xmlFiles : (Array.isArray(targetPathOrDir) ? targetPathOrDir : []);

            for (const file of list) {
                try {
                    if (typeof file !== 'string' || !fs.existsSync(file)) continue;
                    const xmlData = fs.readFileSync(file, 'utf8');
                    const result = await parser.parseStringPromise(xmlData);

                    let root = result.factura || result.comprobanteRetencion || result.notaCredito || result.notaDebito || result.guiaRemision || result.liquidacionCompra;
                    if (!root && result.autorizacion && result.autorizacion.comprobante) {
                        const innerStr = result.autorizacion.comprobante;
                        const innerRes = await parser.parseStringPromise(innerStr);
                        root = innerRes.factura || innerRes.comprobanteRetencion || innerRes.notaCredito || innerRes.notaDebito || innerRes.guiaRemision || innerRes.liquidacionCompra;
                    }

                    if (root && root.infoTributaria) {
                        const info = root.infoTributaria;
                        const infoDoc = root.infoFactura || root.infoCompRetencion || root.infoNotaCredito || root.infoNotaDebito || root.infoGuiaRemision || root.infoLiquidacionCompra || {};

                        worksheet.addRow([
                            info.ruc || '',
                            info.razonSocial || '',
                            info.codDoc || '',
                            `${info.estab || ''}-${info.ptoEmi || ''}-${info.secuencial || ''}`,
                            info.claveAcceso || '',
                            infoDoc.fechaEmision || '',
                            root.fechaAutorizacion || '',
                            infoDoc.importeTotal || infoDoc.valTotal || '0.00'
                        ]);
                    }
                } catch (err) {}
            }

            await workbook.xlsx.writeFile(excelPath);
            return { success: true, filePath: excelPath };
        } catch (e) {
            console.error('[ExcelGenerator] Error en mergeOrCreate:', e.message);
            return { success: false, error: e.message };
        }
    }
}

module.exports = ExcelGenerator;
