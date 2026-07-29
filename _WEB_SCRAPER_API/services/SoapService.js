const https = require('https'); // Importar https
const axios = require('axios');
const xml2js = require('xml2js');
const XmlCleaner = require('./XmlCleaner');

class SoapService {
    constructor(ruc) {
        this.ruc = ruc;
        this.baseUrl = 'https://cel.sri.gob.ec/comprobantes-electronicos-ws/AutorizacionComprobantesOffline';
        // Agente HTTPS para ignorar errores de certificado del SRI
        this.httpsAgent = new https.Agent({
            rejectUnauthorized: false
        });
    }

    async sleep(ms) {
        return new Promise(resolve => setTimeout(resolve, ms));
    }

    async downloadXml(claveAcceso, attempt = 1) {
        const MAX_RETRIES = 3;
        const RETRY_DELAY = 2000;

        try {
            if (attempt > 1) {
                console.log(`[SOAP] 🔄 Intento ${attempt}/${MAX_RETRIES + 1} para ${claveAcceso.substring(0, 10)}...`);
            } else {
                console.log(`[SOAP] Consultando estado legal: ${claveAcceso.substring(0, 10)}...`);
            }

            const soapEnvelope = `<?xml version="1.0" encoding="UTF-8"?>
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/" xmlns:ec="http://ec.gob.sri.ws.autorizacion">
   <soapenv:Header/>
   <soapenv:Body>
      <ec:autorizacionComprobante>
         <claveAccesoComprobante>${claveAcceso}</claveAccesoComprobante>
      </ec:autorizacionComprobante>
   </soapenv:Body>
</soapenv:Envelope>`;

            const response = await axios.post(this.baseUrl, soapEnvelope, {
                httpsAgent: this.httpsAgent, // Usar agente inseguro
                headers: {
                    'Content-Type': 'text/xml; charset=utf-8',
                    'SOAPAction': ''
                },
                timeout: 60000, // 60 segundos
                responseType: 'text',
                responseEncoding: 'utf8',
                validateStatus: () => true // Aceptar cualquier status para manejar errores manualmente
            });

            // --- DETECTOR DE MANTENIMIENTO EN SOAP (Sarah 104) ---
            const dataStr = String(response.data || '');
            if (dataStr.includes('<html') && (dataStr.includes('mantenimiento') || dataStr.includes('servicio no disponible') || dataStr.includes('intentelo mas tarde'))) {
                const err = new Error('⚠️ EL SERVICIO SOAP DEL SRI ESTÁ EN MANTENIMIENTO.');
                err.code = 'SRI_MAINTENANCE';
                throw err;
            }

            if (response.status !== 200) {
                if (response.status === 500 || response.status === 503) {
                    const err = new Error(`Error SRI (${response.status}): Servidor en mantenimiento.`);
                    err.code = 'SRI_MAINTENANCE';
                    throw err;
                }
                throw new Error(`HTTP ${response.status}: ${response.statusText}`);
            }

            let parsed;
            try {
                parsed = await xml2js.parseStringPromise(response.data);
            } catch (parseError) {
                // Si falla el parseo y parece HTML, es mantenimiento
                if (dataStr.includes('<html') || dataStr.includes('<!DOCTYPE html')) {
                    const err = new Error('⚠️ EL SRI DEVOLVIÓ UNA PÁGINA DE ERROR (MANTENIMIENTO).');
                    err.code = 'SRI_MAINTENANCE';
                    throw err;
                }
                throw new Error(`Error parseando respuesta SOAP: ${parseError.message}`);
            }

            // Extraer info de autorización
            const body = parsed['soap:Envelope']?.['soap:Body']?.[0] || parsed['soapenv:Envelope']?.['soapenv:Body']?.[0];
            const authResponse = body?.['ns2:autorizacionComprobanteResponse']?.[0]?.['RespuestaAutorizacionComprobante']?.[0];
            const autorizaciones = authResponse?.['autorizaciones']?.[0];

            if (!autorizaciones || !autorizaciones.autorizacion) {
                throw new Error(`No se encontraron autorizaciones en la respuesta del SRI.`);
            }

            const autorizacion = autorizaciones.autorizacion[0];
            const estado = autorizacion.estado?.[0];
            const fechaAuth = autorizacion.fechaAutorizacion?.[0] || '';
            const numAuth = autorizacion.numeroAutorizacion?.[0] || '';
            const comprobanteInner = autorizacion.comprobante?.[0] || '';

            if (estado !== 'AUTORIZADO') {
                const mensajes = autorizacion.mensajes?.[0]?.mensaje || [];
                const errorMsg = mensajes.map(m => m.mensaje?.[0] || 'Error desconocido').join(', ');

                if (errorMsg.includes('SISTEMA')) {
                    throw new Error(`Error del SRI: ${errorMsg}`);
                }

                throw new Error(`Comprobante no autorizado: ${errorMsg || estado}`);
            }

            if (!comprobanteInner) {
                throw new Error(`El SRI devolvió un estado AUTORIZADO pero sin contenido de comprobante.`);
            }

            // RECONSTRUCCIÓN NUCLEAR: Devolver un XML que contenga la info de autorización
            // Esto permite que XmlSaver y PdfService tengan acceso a la fecha y número de autorización.
            const wrappedXml = `<?xml version="1.0" encoding="UTF-8"?>
<autorizacion>
  <estado>${estado}</estado>
  <numeroAutorizacion>${numAuth}</numeroAutorizacion>
  <fechaAutorizacion>${fechaAuth}</fechaAutorizacion>
  <comprobante><![CDATA[${comprobanteInner}]]></comprobante>
</autorizacion>`;

            console.log(`[SOAP] ✅ Verificado con SRI: ${claveAcceso.substring(0, 10)}...`);
            return XmlCleaner.cleanXmlContent(wrappedXml);

        } catch (error) {
            // Si es mantenimiento detectado arriba, no reintentamos (Nuclear fix Sarah 104)
            if (error.code === 'SRI_MAINTENANCE') throw error;

            // Determinar si debemos reintentar
            const isRetryable =
                error.code === 'ECONNRESET' ||
                error.code === 'ETIMEDOUT' ||
                error.code === 'ECONNABORTED' ||
                error.message.includes('timeout') ||
                error.message.includes('500') ||
                error.message.includes('502') ||
                error.message.includes('503') ||
                error.message.includes('404') ||
                error.message.includes('SISTEMA') ||
                error.message.includes('No se encontraron autorizaciones') ||
                error.message.includes('connect ETIMEDOUT');

            if (isRetryable && attempt <= MAX_RETRIES) {
                const delay = RETRY_DELAY * attempt; // Backoff exponencial: 2s, 4s, 6s
                console.warn(`[SOAP] ⚠️ Error: ${error.message}. Reintentando en ${delay / 1000}s...`);
                await this.sleep(delay);
                return this.downloadXml(claveAcceso, attempt + 1);
            }

            console.error(`[SOAP] ❌ Error definitivo en ${claveAcceso.substring(0, 10)}...: ${error.message}`);

            // Si el error es una falla de conexión después de reintentar, lo tratamos como mantenimiento del servicio SOAP
            if (error.code === 'ECONNRESET' || error.code === 'ECONNABORTED' || error.message.includes('timeout') ||
                error.message.includes('500') || error.message.includes('502') || error.message.includes('503') ||
                error.message.includes('404') || error.message.includes('No se encontraron autorizaciones')) {
                const err = new Error(`⚠️ EL SERVIDOR DE AUTORIZACIONES DEL SRI NO RESPONDE (POSIBLE MANTENIMIENTO). Reintente más tarde.`);
                err.code = 'SRI_MAINTENANCE';
                throw err;
            } else if (error.code === 'ENOTFOUND' || error.code === 'ECONNREFUSED') {
                throw new Error(`No se pudo conectar al servidor oficial del SRI (Verifique su internet)`);
            } else {
                throw error;
            }
        }
    }
}

module.exports = SoapService;