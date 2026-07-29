const express = require('express');
const cors = require('cors');
const path = require('path');
const os = require('os');
const fs = require('fs');
const archiver = require('archiver');

const SyncService = require('./services/SyncService');
const SoapService = require('./services/SoapService');
const XmlSaver = require('./services/XmlSaver');
const ExcelGenerator = require('./services/ExcelGenerator');
const TxtParser = require('./services/TxtParser');
const PdfService = require('./services/PdfService');

// In-memory store for generated zip files { sessionId: { path: string, stats: object } }
const tempSessions = new Map();

const app = express();
app.use(cors());
app.use(express.json());
app.use(express.static(path.join(__dirname, 'public')));

app.post('/api/descargar-sri', async (req, res) => {
    const { ruc, pass, year, month, type, mode } = req.body;
    
    if (!ruc || !pass || !year || !month) {
        return res.status(400).json({ error: "Faltan parámetros obligatorios (ruc, pass, year, month)" });
    }

    try {
        console.log(`[+] Iniciando trabajo para RUC: ${ruc} - MODO: ${mode}`);
        
        const scraper = new SyncService(ruc, year, month, type || 'ALL_IN_ONE', ruc, pass, mode || 'RECIBIDOS');
        
        const scrapeResult = await new Promise((resolve, reject) => {
            const mockEvent = {
                reply: (channel, data) => {},
                sender: {
                    send: async (channel, data) => {
                        console.log(`[STATUS] ${data.step} - ${data.message || ''}`);
                        
                        if (data.step === 'ERROR') {
                            reject(new Error(data.message || 'Error en sincronizador'));
                        }
                        
                        if (data.step === 'TABLE_DETECTED') {
                            try {
                                const result = await scraper.scrapeTable(mockEvent);
                                if (!result.success) {
                                    reject(new Error(result.error || 'Error al descargar tabla'));
                                } else if (!result.morePending) {
                                    resolve(result); // Terminado
                                } else {
                                    console.log(`[ORQUESTADOR] Más tablas pendientes, esperando...`);
                                }
                            } catch (e) {
                                reject(e);
                            }
                        }
                    }
                }
            };
            scraper.start(mockEvent).catch(reject);
        });

        if (!scrapeResult || !scrapeResult.success) {
            return res.status(500).json({ error: scrapeResult?.error || 'Error al descargar la tabla' });
        }

        const downloadBaseDir = scrapeResult.path;
        console.log(`[ORQUESTADOR] Scrape finalizado. BaseDir: ${downloadBaseDir}`);

        // Extract claves (TXT for Recibidos, XMLs for Emitidos)
        const getFilesByExt = (dir, ext) => {
            let results = [];
            if (!fs.existsSync(dir)) return [];
            const list = fs.readdirSync(dir);
            list.forEach(file => {
                const fullPath = path.join(dir, file);
                if (fs.statSync(fullPath).isDirectory()) {
                    results = results.concat(getFilesByExt(fullPath, ext));
                } else if (file.toLowerCase().endsWith(ext)) {
                    results.push(fullPath);
                }
            });
            return results;
        };
        
        const txtFiles = getFilesByExt(downloadBaseDir, '.txt');
        let allClaves = [];
        for (const file of txtFiles) {
            const content = fs.readFileSync(file, 'utf-8');
            const claves = TxtParser.extractClaves(content);
            allClaves.push(...claves);
        }
        allClaves = [...new Set(allClaves)];

        const xmlFiles = getFilesByExt(downloadBaseDir, '.xml');
        let preDownloadedXmlClaves = [];
        for (const file of xmlFiles) {
            const basename = require('path').basename(file, '.xml');
            if (basename.length === 49) preDownloadedXmlClaves.push(basename);
        }
        preDownloadedXmlClaves = [...new Set(preDownloadedXmlClaves)];

        console.log(`[ORQUESTADOR] Encontradas ${allClaves.length} claves en TXT, ${preDownloadedXmlClaves.length} XMLs directos.`);

        let excelResult = null;
        let finalStatsCount = 0;
        if (allClaves.length > 0) {
            const soapService = new SoapService(ruc);
            const xmls = [];
            const successfulClaves = [];
            
            for (let i = 0; i < allClaves.length; i++) {
                const clave = allClaves[i];
                try {
                    console.log(`[ORQUESTADOR] Descargando XML via SOAP ${i + 1}/${allClaves.length} - ${clave}`);
                    const xml = await soapService.downloadXml(clave);
                    xmls.push(xml);
                    successfulClaves.push(clave);
                } catch (e) {
                    console.error(`[ORQUESTADOR] Error descargando XML ${clave}: ${e.message}`);
                }
            }
            
            if (xmls.length > 0) {
                console.log(`[ORQUESTADOR] Guardando ${xmls.length} XMLs...`);
                await XmlSaver.saveByType(xmls, successfulClaves, ruc, { year, month, forceDirectory: true });
                
                if (mode === 'EMITIDOS') {
                    console.log(`[ORQUESTADOR] Generando PDFs para Emitidos...`);
                    const pdfDir = path.join(downloadBaseDir, 'FACTURAS_EMITIDAS', 'PDF');
                    await fs.promises.mkdir(pdfDir, { recursive: true });
                    for (let i = 0; i < xmls.length; i++) {
                        const clave = successfulClaves[i];
                        const xml = xmls[i];
                        if (xml && xml.includes('Factura')) {
                            const pdfPath = path.join(pdfDir, `${clave}.pdf`);
                            try {
                                await PdfService.generateRide(xml, pdfPath);
                            } catch (e) {
                                console.error(`[PdfService] Error generando PDF para ${clave}:`, e.message);
                            }
                        }
                    }
                    try {
                        await PdfService.destroy(); // Clean up puppeteer browser
                    } catch (e) {}
                }
            }
            const finalXmlFiles = getFilesByExt(downloadBaseDir, '.xml');
            console.log(`[ORQUESTADOR] Generando Excel a partir de ${finalXmlFiles.length} XMLs...`);
            excelResult = await ExcelGenerator.mergeOrCreate(downloadBaseDir, ruc, new Set(), new Set(), finalXmlFiles, year, month);
            finalStatsCount = finalXmlFiles.length;
        } else {
            const finalXmlFiles = getFilesByExt(downloadBaseDir, '.xml');
            console.log(`[ORQUESTADOR] Generando Excel a partir de ${finalXmlFiles.length} XMLs...`);
            excelResult = await ExcelGenerator.mergeOrCreate(downloadBaseDir, ruc, new Set(), new Set(), finalXmlFiles, year, month);
            finalStatsCount = finalXmlFiles.length;
        }

        if (!fs.existsSync(downloadBaseDir)) {
            return res.status(404).json({ error: "El directorio base no existe después de procesar." });
        }

        const sessionId = Date.now().toString(36) + Math.random().toString(36).substr(2);
        
        const validExcelPath = excelResult && excelResult.success && excelResult.filePath ? excelResult.filePath : null;

        const stats = {
            success: true,
            downloaded: finalStatsCount,
            scanned: finalStatsCount,
            renamed: finalStatsCount,
            total: finalStatsCount,
            excelUrl: validExcelPath ? `/api/download-excel?sessionId=${sessionId}` : null
        };
        
        if (validExcelPath) {
            tempSessions.set(sessionId, { path: validExcelPath, fileName: require('path').basename(validExcelPath), stats });
        }

        console.log(`[+] Proceso completo. Enviando JSON al cliente.`);
        res.json(stats);

    } catch (error) {
        console.error(`[!] Error Crítico:`, error);
        res.status(500).json({ error: error.message || "Error interno del servidor" });
    }
});

app.get('/api/download-excel', (req, res) => {
    const { sessionId } = req.query;
    if (!sessionId || !tempSessions.has(sessionId)) {
        return res.status(404).json({ error: 'Archivo no encontrado o expirado' });
    }

    const sessionData = tempSessions.get(sessionId);
    res.download(sessionData.path, sessionData.fileName, (err) => {
        if (!err) {
            // Eliminar solo de tempSessions, no del disco porque es el original
            tempSessions.delete(sessionId);
        }
    });
});

const PORT = process.env.PORT || 3000;
app.listen(PORT, () => {
    console.log(`[+] Scraper API Server running on port ${PORT}`);
});
