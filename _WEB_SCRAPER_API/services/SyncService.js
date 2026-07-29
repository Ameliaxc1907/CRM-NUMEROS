const { chromium } = require('playwright-extra');
const stealth = require('puppeteer-extra-plugin-stealth')();
const path = require('path');
const fs = require('fs');

const axios = require('axios');
const ExcelGenerator = require('./ExcelGenerator');
const SoapService = require('./SoapService'); // TURBO MODE: Sarah 104

chromium.use(stealth);

class SyncService {
    constructor(ruc, year, month, type, user, pass, mode = 'RECIBIDOS') {
        this.ruc = ruc;
        this.mode = mode.toUpperCase();
        this.year = year;
        this.month = month;
        // Soporte multi-tipo (Sarah 104 - Multi-Session)
        if (typeof type === 'string' && type.includes(',')) {
            this.typesQueue = type.split(',').map(t => t.trim());
            this.currentTypeIdx = 0;
            this.type = this.typesQueue[0];
            this.isMultiType = true;
        } else if (type === 'ALL_IN_ONE' || !type) {
            // Sarah 104 - Multi-Session Auto Queue (v3.0.7)
            const typeQueueRecibidos = [1, 2, 3, 4, 6]; // Factura, Liq Compra, N/C, N/D, Retencion
            const typeQueueEmitidos = [1, 2, 3, 4, 6, 5]; // Factura, Liq Compra, N/C, N/D, Retencion, Guia
            this.typesQueue = this.mode === 'RECIBIDOS' ? typeQueueRecibidos : typeQueueEmitidos;
            this.currentTypeIdx = 0;
            this.type = this.typesQueue[0];
            this.isMultiType = true;
        } else {
            this.typesQueue = [type];
            this.currentTypeIdx = 0;
            this.type = type;
            this.isMultiType = false;
        }

        console.log(`[SyncService] 🛠️ Cola de tipos configurada: [${this.typesQueue.join(', ')}] (Total: ${this.typesQueue.length})`);

        this.user = user;
        this.pass = pass;
        this.browser = null;
        this.page = null;
        this.isSyncing = false;
        this.isStopping = false;

        // Estado de automatización
        this.alreadyRedirected = false;
        this.alreadyAutomated = false;
        this.alreadyLoggedIn = false;
        this.isProcessingAutomation = false;
        this.lastAuthErrorSent = false;
        this.isMonitorRunning = false;

        // Acumuladores globales
        this.totalDownloadedCount = 0;
        this.totalSkippedCount = 0;
        this.totalFoundCount = 0;
        this.allDownloadedClaves = new Set();
        this.globalFailedClaves = []; // BCR: Rastreo de fallos para evitar descuadres
        this.sriHasNoData = false; // Flag Sarah 104: Evita bloqueos en fases vacías
        this.currentSearchDay = 1; // Inicializar día de búsqueda por defecto

        this.updateTypeName();
    }

    updateTypeName() {
        const currentType = String(this.typesQueue[this.currentTypeIdx]);
        
        if (this.mode === 'EMITIDOS') {
            const emitidoMap = {
                "1": "FACTURAS_EMITIDAS",
                "6": "RETENCIONES_EMITIDAS",
                "5": "GUIASREMISION_EMITIDAS",
                "3": "NOTASDECREDITO_EMITIDAS",
                "4": "NOTASDEDEBITO_EMITIDAS",
                "2": "LIQUIDACIONES_EMITIDAS"
            };
            this.typeName = emitidoMap[currentType] || `TIPO_${currentType}_EMITIDAS`;
        } else {
            // Nomenclatura Sarah 104 Premium (v2.9.10)
            const recibidosMap = {
                "1": "FACTURAS_RECIBIDAS",
                "3": "NOTASDECREDITO_RECIBIDAS",
                "4": "NOTASDEDEBITO_RECIBIDAS",
                "6": "RETENCIONES_RECIBIDAS",
                "2": "LIQUIDACIONES_RECIBIDAS",
                "5": "GUIASREMISION_RECIBIDAS"
            };
            this.typeName = recibidosMap[currentType] || `TIPO_${currentType}_RECIBIDAS`;
        }
        this.type = currentType;
    }

    async stop() {
        if (this.isStopping) return;
        this.isStopping = true; // Señal de parada inmediata
        this.stopAutomation();
        this.isSyncing = false;

        try {
            if (this.browser) {
                console.log('[SyncService] 🛑 Deteniendo motor de navegación...');
                await this.browser.close().catch(() => { });
            }
        } catch (e) { } finally {
            this.browser = null;
            this.page = null;
            this.alreadyAutomated = false;
        }
    }

    /**
     * Limpia el intervalo de automatización de forma segura.
     */
    stopAutomation() {
        if (this.checkInterval) {
            console.log('[SyncService] 🛑 Deteniendo bucle de automatización...');
            clearInterval(this.checkInterval);
            this.checkInterval = null;
        }
        this.isProcessingAutomation = false;
    }

    /**
     * Traduce errores técnicos de Playwright/Navegador a lenguaje humano.
     */
    translateError(error) {
        if (!error) return 'Error desconocido en el proceso.';
        const msg = error.message || String(error);

        if (msg.includes('closed') || msg.includes('Target closed') || msg.includes('browser has been closed')) {
            return 'Sincronización interrumpida. El navegador se cerró o el portal del SRI perdió la conexión.';
        }
        if (msg.includes('timeout') || msg.includes('waiting for selector')) {
            return 'El portal del SRI tardó demasiado en responder (Timeout). Por favor, intenta de nuevo.';
        }
        if (msg.includes('net::ERR')) {
            return 'Error de red al conectar con el SRI. Verifica tu conexión a internet.';
        }
        if (msg.includes('500') || msg.includes('502') || msg.includes('503') || msg.includes('504')) {
            return '⚠️ EL SERVIDOR DEL SRI ESTÁ FUERA DE SERVICIO O EN MANTENIMIENTO. Por favor, intente más tarde.';
        }
        if (msg.includes('no exists') || msg.includes('No se encontraron')) {
            return 'No se encontraron documentos para el periodo seleccionado.';
        }

        return `Aviso SRI: ${msg}`;
    }

    async refreshPage() {
        if (this.page && !this.page.isClosed()) {
            console.log('[SyncService] 🔄 Refresco manual solicitado por el usuario.');
            await this.page.reload({ waitUntil: 'domcontentloaded' }).catch(() => { });
            this.alreadyAutomated = false;
            this.alreadyLoggedIn = false; // Permitir re-login si el refresco lo sacó
        }
    }

    async start(event) {
        if (this.isSyncing) return { success: false, error: 'Proceso ya en marcha.' };
        this.isSyncing = true;
        this.isStopping = false;
        this.isMonitorRunning = false;
        this.syncStartTime = Date.now(); // Record start time for duration tracking

        console.log(`[SyncService] 🚀 Iniciando Smart Sync v2.8.34-ULTRA-TURBO para RUC: ${this.ruc} (${this.typeName})`);

        try {
            // Emitir estado inicial para capturar el typeName (Sarah 104)
            event.sender.send('sync-status', {
                step: 'STARTING',
                typeName: this.typeName,
                message: 'Iniciando conexión con el portal del SRI...'
            });

            // Race Condition Check 1
            if (this.isStopping) return;

            this.browser = await chromium.launch({
                headless: false,
                args: ['--start-maximized']
            });

            // Race Condition Check 2 (Si stop() fue llamado mientras launch() corría)
            if (this.isStopping) {
                console.log('[SyncService] Deteniendo inicio por solicitud de usuario...');
                await this.browser.close();
                this.browser = null;
                return;
            }

            const context = await this.browser.newContext({
                viewport: null,
                acceptDownloads: true  // Necesario para waitForEvent('download')
            });
            this.page = await context.newPage();

            // Espejo de logs del navegador a la terminal (BCR)
            this.page.on('console', msg => {
                if (msg.type() === 'log' || msg.type() === 'warning' || msg.type() === 'error') {
                    console.log(`[Browser] ${msg.text()}`);
                }
            });

            let attempts = 0;
            let connected = false;
            while (attempts < 2 && !connected) {
                attempts++;
                try {
                    console.log(`[SyncService] Intento de conexión ${attempts}/2 al portal SRI...`);
                    await this.page.goto('https://srienlinea.sri.gob.ec/sri-en-linea/contribuyente/perfil', { timeout: 45000 });
                    connected = true;
                } catch (error) {
                    if (attempts >= 2) {
                        if (error.name === 'TimeoutError' || error.message.includes('Timeout')) {
                            throw new Error('No se pudo iniciar el motor de automatización. PORTAL SRI lento');
                        }
                        throw error;
                    }
                    console.warn(`[SyncService] Timeout en intento ${attempts}. Reintentando...`);
                    await this.page.waitForTimeout(2000);
                }
            }

            this.alreadyRedirected = false;
            this.alreadyAutomated = false;

            this.checkInterval = setInterval(async () => {
                if (this.isProcessingAutomation || this.isStopping || this.isSyncing) return;

                if (!this.page || this.page.isClosed()) {
                    await this.stop(); // Safe cleanup
                    return;
                }

                const url = this.page.url();

                // --- DETECTOR DE MANTENIMIENTO / ERROR SRI (Sarah 104 + v2.8.16) ---
                const isMaintenance = await this.page.evaluate(() => {
                    const text = document.body.innerText.toLowerCase();
                    const isErrorPage = text.includes('no se puede acceder') || text.includes('ha tardado demasiado') || text.includes('err_connection_');
                    return text.includes('en mantenimiento')
                        || text.includes('servicio no disponible')
                        || text.includes('ha ocurrido un error')
                        || text.includes('indisponibilidad')
                        || text.includes('lamentamos los inconvenientes')
                        || text.includes('estamos trabajando para solventar')
                        || isErrorPage;
                }).catch(() => false);

                if (isMaintenance) {
                    this.sriErrorAutoRetry = (this.sriErrorAutoRetry || 0) + 1;
                    if (this.sriErrorAutoRetry <= 2) {
                        // Auto-recovery: igual que recarga manual (puede ser error momentáneo del SRI)
                        console.warn(`[SyncService] ⚠️ Página de error SRI detectada. Auto-recarga ${this.sriErrorAutoRetry}/2 en 15s...`);
                        event.sender.send('sync-status', {
                            step: 'CONNECTING',
                            message: `⚠️ El SRI devolvió error momentáneo. Reintentando automáticamente (${this.sriErrorAutoRetry}/2)...`,
                            typeName: this.typeName
                        });
                        await new Promise(r => setTimeout(r, 15000));
                        await this.page.reload({ waitUntil: 'domcontentloaded' }).catch(() => { });
                        this.alreadyAutomated = false; // Forzar re-consulta tras reload
                    } else {
                        // Persistente: parar definitivamente
                        console.log('[SyncService] 🛑 Error SRI persistente tras 2 recargas. Deteniendo.');
                        event.sender.send('sync-status', {
                            step: 'ERROR',
                            message: '⚠️ EL PORTAL DEL SRI ESTÁ CON PROBLEMAS PERSISTENTES. No es posible procesar en este momento. Intente más tarde.',
                            typeName: this.typeName
                        });
                        this.sriErrorAutoRetry = 0;
                        await this.stop();
                        return;
                    }
                } else {
                    this.sriErrorAutoRetry = 0; // Resetear si la página carga bien
                }

                // --- AUTO-LOGIN ENGINE (Sarah 104) ---
                if (url.includes('/auth/realms/Internet')) {
                    // 1. Detectar Error de Autenticación (Proactivo)
                    const authError = await this.page.evaluate(() => {
                        const err = document.querySelector('.alert-error, #kc-feedback-wrapper, .kc-feedback-text');
                        return err ? err.innerText.trim() : null;
                    }).catch(() => null);

                    if (authError && (authError.includes('inválida') || authError.includes('incorrecto') || authError.includes('Intento fallido'))) {
                        if (!this.lastAuthErrorSent) {
                            console.log('[SyncService] ❌ Auth Error:', authError);
                            event.sender.send('sync-status', {
                                step: 'ERROR',
                                message: 'Error de acceso: ' + authError
                            });
                            this.lastAuthErrorSent = true;
                            this.stop(); // Detener el navegador tras fallo de credenciales
                            return; // Salir del bucle actual
                        }
                    } else {
                        this.lastAuthErrorSent = false;
                    }

                    // 2. Inyección de Credenciales
                    if (this.user && this.pass && !this.alreadyLoggedIn) {
                        try {
                            const userInp = await this.page.$('#usuario');
                            if (userInp && await userInp.isVisible()) {
                                const passInp = await this.page.$('#password');
                                if (passInp && await passInp.isVisible()) {
                                    console.log('[SyncService] 🔐 Detectada pantalla de Login (Astrobot Core). Inyectando...');
                                    event.sender.send('sync-status', {
                                        step: 'CONNECTING',
                                        message: 'Ingresando credenciales en el portal del SRI...'
                                    });
                                    this.alreadyLoggedIn = true;

                                    await userInp.click({ clickCount: 3 });
                                    await userInp.press('Backspace');
                                    await userInp.type(this.user, { delay: 50 });

                                    await this.page.waitForTimeout(300);

                                    await passInp.focus();
                                    await passInp.type(this.pass, { delay: 80 });

                                    await this.page.waitForTimeout(600);
                                    await this.page.click('#kc-login', { force: true }).catch(() => { });
                                }
                            } else {
                                // Si estamos en la URL de login pero no hay input tras 4 segundos, podría ser la "Pantalla Negra"
                                this.loginWaitCount = (this.loginWaitCount || 0) + 1;
                                if (this.loginWaitCount > 3) { // ~6-8 segundos en la URL sin formulario
                                    console.warn('[SyncService] ⚠️ Detectada posible pantalla negra o carga lenta. Reintentando navegación...');
                                    this.loginWaitCount = 0;
                                    await this.page.reload({ waitUntil: 'domcontentloaded' }).catch(() => { });
                                }
                            }
                        } catch (e) {
                            console.error('[SyncService] Error en inyección core:', e.message);
                        }
                    }
                } else {
                    this.loginWaitCount = 0; // Reset si salimos de la URL
                    this.lastAuthErrorSent = false;
                }

                if (url.includes('contribuyente/perfil') && !this.alreadyRedirected) {
                    const redirCode = this.mode === 'EMITIDOS' ? '60' : '57';
                    console.log(`[SyncService] Login detectado. Navegando vía Redirección Maestra (Core) -> ${redirCode}...`);
                    this.alreadyRedirected = true;
                    await this.page.goto(`https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=${redirCode}&idGrupo=55`, { timeout: 60000, waitUntil: 'domcontentloaded' }).catch(e => {
                        console.warn(`[SyncService] Timeout o caída en redirección inicial: ${e.message}. Reintentando por goteo...`);
                        this.alreadyRedirected = false; // Permitir reintento si no cambió la url
                    });
                    return;
                }

                // 🚨 Blindaje de Red: Detección Nuclear de Errores de Conexión (Sarah 104)
                const isConnectionError = await this.page.evaluate(() => {
                    const txt = document.body.innerText.toLowerCase();
                    const title = document.title.toLowerCase();
                    return txt.includes('err_connection_reset') || 
                           txt.includes('no se puede acceder a este sitio') || 
                           txt.includes('se ha restablecido la conexión') ||
                           txt.includes('502 bad gateway') ||
                           txt.includes('503 service unavailable') ||
                           txt.includes('504 gateway timeout') ||
                           title.includes('error') ||
                           title.includes('vaya...') ||
                           document.querySelector('div.error-code') !== null;
                }).catch(() => false);

                if (isConnectionError) {
                    console.warn('[SyncService] 🌪️ Error de red detectado (ERR_CONNECTION/GATEWAY/SRI_CAIDO). Aplicando Blindaje de Refresco...');
                    event.sender.send('sync-status', { step: 'CONNECTING', typeName: this.typeName, message: '🌪️ Error de red/SRI. Refrescando portal...' });
                    await this.page.reload({ waitUntil: 'domcontentloaded', timeout: 30000 }).catch(() => { });
                    await this.page.waitForTimeout(2000);
                    return;
                }

                if (url.includes('j_security_check') || url.includes('tuportal-internet/accederAplicacion.jspa')) {
                    this.redirectionWaitCount = (this.redirectionWaitCount || 0) + 1;
                    if (this.redirectionWaitCount > 8) { // ~16 segundos atascado
                        console.warn('[SyncService] ⚠️ Portal atascado en login/redirección. Forzando rescate...');
                        this.redirectionWaitCount = 0;
                        await this.page.goto('https://srienlinea.sri.gob.ec/sri-en-linea/inicio/noticias', { waitUntil: 'domcontentloaded', timeout: 30000 }).catch(() => { });
                        return;
                    }
                    return;
                } else {
                    this.redirectionWaitCount = 0;
                }

                const hasConsultarBtn = await this.page.evaluate(() => {
                    // 1. CRITERIO DEFINITIVO: Presencia de los selectores del formulario de búsqueda
                    const searchFormSelectors = [
                        'input[id*="calendarFechaDesde_input"]', 
                        'input[id*="FechaEmision"]', 
                        'select[id*="frmPrincipal:ano"]',
                        'select[id*="frmPrincipal:mes"]',
                        'input[id*="rucConsultante"]'
                    ];
                    if (searchFormSelectors.some(sel => !!document.querySelector(sel))) return true;

                    // 2. Botón Consultar real (no un enlace de menú)
                    const btn = document.querySelector('button[id*="btnConsultar"], button[id*="btnBuscar"], input[type="button"][value*="Consultar"], button.ui-button:not(.ui-menuitem-link)');
                    if (btn && btn.innerText.includes('Consultar') && !btn.closest('.ui-breadcrumb') && !btn.closest('.ui-menu') && btn.offsetParent !== null) return true;
                    if (btn && btn.value && btn.value.includes('Consultar') && btn.offsetParent !== null) return true;

                    // 3. Texto descriptivo del formulario (Último recurso)
                    const bodyText = document.body.innerText;
                    return (bodyText.includes('Ruc/Cédula/Pasaporte') && bodyText.includes('Estado autorización') && bodyText.includes('Establecimiento'));
                }).catch(() => false);

                const isMenuPage = (url.includes('consultas/menu.jsf') || url.includes('tuportal-internet')) && !hasConsultarBtn;
                
                // Debug log (Opcional - solo si se atasca)
                if (url.includes('menu.jsf')) console.log(`[SyncService] Detectado ${url}. Botón Consultar: ${hasConsultarBtn}`);
                
                // 2. Lógica de Navegación Previa (Si estamos en el Menú y queremos ir a Emitidos)
                if (isMenuPage && this.mode === 'EMITIDOS' && !this.alreadyAutomated) {
                    console.log('[SyncService] Estamos en el Menú. Navegando a sección Emitidos...');
                    this.isProcessingAutomation = true; // Bloqueo para evitar clics repetitivos
                    await this.page.click('a:has-text("Comprobantes electrónicos emitidos"), a > span:has-text("Comprobantes electrónicos emitidos")').catch(()=>{});
                    await this.page.waitForTimeout(1000); // Reducido para mayor velocidad
                    this.isProcessingAutomation = false;
                    return;
                }
                
                const isConsultationPage = (url.includes('consultas/principal.jsf') ||
                    url.includes('comprobantes-electronicos-recibidos') ||
                    url.includes('emision/comprobantes.jsf') ||
                    hasConsultarBtn) && !isMenuPage;

                if (isConsultationPage && !this.alreadyAutomated) {
                    this.isProcessingAutomation = true; // Bloqueo
                    
                    try {
                        // Navegación específica de Emitidos desde menú principal (Para sortear errores 404 de navegación directa SRI)
                        // Redirección directa eliminada. isConsultationPage se encarga ahora de detectar si estamos listos.

                        // PAGE CORRECTION LOGIC (RECIBIDOS VS EMITIDOS)
                        const onWrongPage = (this.mode === 'RECIBIDOS' && (url.includes('menu.jsf') || url.includes('emitidos'))) ||
                                            (this.mode === 'EMITIDOS' && url.includes('recibidos'));

                        if (onWrongPage) {
                            console.log(`[SyncService] 🔄 Corrección Híbrida de Página. Modo: ${this.mode}. Redirigiendo...`);
                            const redirCode = this.mode === 'EMITIDOS' ? '60' : '57';
                            
                            // 1. Intentamos interactuar físicamente si la opción está disponible (Evita 404 Emitidos)
                            if (this.mode === 'EMITIDOS' && await this.page.isVisible('a:has-text("Facturación Electrónica"), span:has-text("Facturación Electrónica")')) {
                                try {
                                    if(await this.page.isVisible('ul > li:has-text("Facturación Electrónica")')) await this.page.click('ul > li:has-text("Facturación Electrónica")');
                                    if(await this.page.isVisible('ul > li:has-text("Producción")')) await this.page.click('ul > li:has-text("Producción")');
                                    if(await this.page.isVisible('ul > li:has-text("Consultas")')) await this.page.click('ul > li:has-text("Consultas")');
                                    await this.page.click('a:has-text("Comprobantes electrónicos emitidos")');
                                    await this.page.waitForTimeout(1000);
                                } catch(e) {}
                            } else {
                                // 2. Fallback: master redirect
                                await this.page.goto(`https://srienlinea.sri.gob.ec/tuportal-internet/accederAplicacion.jspa?redireccion=${redirCode}&idGrupo=55`, { waitUntil: 'domcontentloaded' }).catch(() => { });
                            }
                            this.isProcessingAutomation = false;
                            this.redirectionWaitCount = 0;
                            return;
                        }

                        const isLoginPage = await this.page.isVisible('[id="usuario"]').catch(() => false);
                        if (isLoginPage) {
                            this.isProcessingAutomation = false;
                            return;
                        }
                        // --- ESTRATEGIA NUCLEAR ASTROBOT CORE (Sarah 104) ---
                        const yearSel = 'select[id="frmPrincipal:ano"]';
                        const monthSel = 'select[id="frmPrincipal:mes"]';
                        const daySel = 'select[id="frmPrincipal:dia"]';
                        const typeSel = 'select[id="frmPrincipal:cmbTipoComprobante"]';

                        // 1. Detección de Estado "Ocupado" del SRI (Sarah 104)
                        const isSRIBusy = await this.page.evaluate(() => {
                            const isVisible = (el) => {
                                if (!el) return false;
                                const style = window.getComputedStyle(el);
                                return style.display !== 'none' && style.visibility !== 'hidden' && el.offsetWidth > 0;
                            };
                            const spinner = document.querySelector('div[id="statusDialog_content"]');
                            const blockUI = document.querySelector('.ui-blockui');
                            const loading = document.querySelector('.ui-widget-overlay');
                            return isVisible(spinner) || isVisible(blockUI) || isVisible(loading);
                        }).catch(() => false);

                        if (isSRIBusy) {
                            event.sender.send('sync-status', {
                                step: 'CONNECTING',
                                message: 'Portal SRI ocupado... esperando carga.'
                            });
                            this.isProcessingAutomation = false;
                            return;
                        }

                        event.sender.send('sync-status', {
                            step: 'CONNECTING',
                            message: 'Estableciendo filtros de búsqueda...'
                        });

                        // 2. Obtener Estado Actual de Filtros
                        let currentYear = '', currentMonth = '', currentDay = '';
                        if (this.mode !== 'EMITIDOS') {
                            [currentYear, currentMonth, currentDay] = await Promise.all([
                                this.page.inputValue(yearSel, { timeout: 2000 }).catch(() => ''),
                                this.page.inputValue(monthSel, { timeout: 2000 }).catch(() => ''),
                                this.page.inputValue(daySel, { timeout: 2000 }).catch(() => '')
                            ]);
                        }

                        const targetType = String(this.type);
                        const targetLabel = this.typeName;

                        // 3. Ejecutar Secuencia de Selección (Astrobot Style)
                        let needsUpdate = false;

                        if (this.mode !== 'EMITIDOS') {
                            const targetYear = String(this.year);
                            const targetMonth = String(this.month);
                            const targetDay = "0"; // Todos

                            // Año
                            if (currentYear !== targetYear) {
                                console.log(`[SyncService] Corrigiendo Año: ${currentYear} -> ${targetYear}`);
                                await this.page.selectOption(yearSel, { value: targetYear }, { timeout: 2000 }).catch(() => { });
                                needsUpdate = true;
                            }

                            // Mes
                            if (currentMonth !== targetMonth) {
                                console.log(`[SyncService] Corrigiendo Mes: ${currentMonth} -> ${targetMonth}`);
                                await this.page.selectOption(monthSel, { value: targetMonth }, { timeout: 2000 }).catch(() => { });
                                needsUpdate = true;
                            }

                            // Día (Todos)
                            if (currentDay !== targetDay) {
                                console.log(`[SyncService] Corrigiendo Día: ${currentDay} -> Todos`);
                                await this.page.selectOption(daySel, { value: targetDay }, { timeout: 2000 }).catch(() => { });
                                needsUpdate = true;
                            }
                            
                            if (needsUpdate) {
                                // Esperar a que el SRI procese los cambios de filtros básicos de una sola vez
                                await this.page.waitForTimeout(600);
                            }
                        }

                        if (this.mode === 'EMITIDOS') {
                            this.isDailyMode = true; // Volver al modo Estable que funcionaba
                            
                            const targetMonthStr = String(this.month).padStart(2, '0');
                            const targetYearStr = String(this.year);
                            
                            if (!this.currentSearchDay) this.currentSearchDay = 1;

                            const fromDateStr = `${String(this.currentSearchDay).padStart(2, '0')}/${targetMonthStr}/${targetYearStr}`;
                            const dateFromInput = 'input[id*="calendarFechaDesde_input"], input[id*="FechaEmision"]';
                            const dateToInput = 'input[id*="calendarFechaHasta_input"], input[id*="FechaEmision"]';

                            const currentFrom = (await this.page.inputValue(dateFromInput).catch(() => '')).trim();

                            if (currentFrom !== fromDateStr) {
                                console.log(`[SyncService] Sincronizando Fecha: [${currentFrom}] -> Objetivo [${fromDateStr}]`);
                                await this.page.evaluate(({ fSel, tSel, fVal }) => {
                                    const setV = (sel, val) => {
                                        const el = document.querySelector(sel);
                                        if (el) {
                                            el.focus();
                                            el.value = val;
                                            el.dispatchEvent(new Event('input', { bubbles: true }));
                                            el.dispatchEvent(new Event('change', { bubbles: true }));
                                            el.dispatchEvent(new Event('blur', { bubbles: true }));
                                        }
                                    };
                                    setV(fSel, fVal);
                                    if (tSel !== fSel) setV(tSel, fVal);
                                    
                                    // Limpiar filtros secundarios
                                    document.querySelectorAll('input[id*="PuntoEmision"], select[id*="PuntoEmision"], input[id*="Establecimiento"], select[id*="Establecimiento"]').forEach(f => {
                                        if (f.tagName === 'SELECT') { if (f.value !== '0' && f.value !== '') { f.value = '0'; f.dispatchEvent(new Event('change', { bubbles: true })); } }
                                        else { if (f.value !== '') { f.value = ''; f.dispatchEvent(new Event('change', { bubbles: true })); } }
                                    });
                                }, { fSel: 'input[id*="calendarFechaDesde_input"], input[id*="FechaEmision"]', tSel: 'input[id*="calendarFechaHasta_input"], input[id*="FechaEmision"]', fVal: fromDateStr });
                                
                                await this.page.waitForTimeout(300); // Speed up
                                needsUpdate = true;
                            }
                        }

                        // Tipo (Estrategia JET - Sarah 104)
                        const currents = await this.page.evaluate((sel) => {
                            const el = document.querySelector(sel);
                            return el && el.options[el.selectedIndex] ? {
                                text: el.options[el.selectedIndex].text,
                                value: el.value // Capture ID/Value
                            } : { text: '', value: '' };
                        }, typeSel).catch(() => ({ text: '', value: '' }));

                        const currentLabel = currents.text;
                        const currentValue = currents.value;

                        // Normalización para evitar bucles por plurales/singulares
                        const norm = (s) => s.toUpperCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/S$/, '').trim();
                        // Primary Check: Value (ID) match is definitive
                        const isValueMatch = String(currentValue) === String(targetType);
                        // Secondary Check: Label match (Fallback)
                        const isLabelMatch = norm(currentLabel) === norm(targetLabel);

                        const isMatch = isValueMatch || isLabelMatch;

                        // Si el label no coincide, forzamos selección por VALOR (Lo más rápido)
                        if (!isMatch) {
                            console.log(`[SyncService] Sincronizando Tipo Comprobante: "${currentLabel}" (ID: ${currentValue}) -> "${targetLabel}" (ID: ${targetType})`);

                            try {
                                await this.page.selectOption(typeSel, targetType);
                            } catch (eValue) {
                                try {
                                    await this.page.selectOption(typeSel, { label: targetLabel });
                                } catch (eLabel) {
                                    const bestValue = await this.page.evaluate((arg) => {
                                        const [selSelector, txt] = arg;
                                        const sel = document.querySelector(selSelector);
                                        if (!sel) return null;
                                        const norm = (s) => s.toUpperCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim();
                                        const targetNorm = norm(txt);
                                        for (let opt of sel.options) {
                                            if (norm(opt.text).includes(targetNorm) || targetNorm.includes(norm(opt.text))) return opt.value;
                                        }
                                        return null;
                                    }, [typeSel, targetLabel]);
                                    if (bestValue) await this.page.selectOption(typeSel, bestValue);
                                }
                            }
                            await this.page.waitForTimeout(400);
                            needsUpdate = true;
                        }

                        // 3. Verificación y Disparo (Sarah 104)
                        if (!needsUpdate && !this.alreadyAutomated) {
                            console.log(`[SyncService] 🎯 Filtros Verificados: [Día ${this.currentSearchDay}]. Disparando Consultar...`);
                            event.sender.send('sync-status', {
                                step: 'CONNECTING',
                                message: 'Filtros listos. Consultando al SRI...'
                            });
                            // A. Intento de click quirúrgico y nativo coordinado (Sarah 104)
                            console.log(`[SyncService] Filtros Verificados. Disparando Consultar (Sincronización Estable)...`);

                            const fireConsultar = async () => {
                                try {
                                    // 1. Detección de ocupado preventiva (Basada en visibilidad de elementos - v2.9.0)
                                    // Eliminada la dependencia de window._solving_captcha que causaba el estancamiento

                                    // 1.5 Limpieza de nodos antiguos (Estabilización SRI + Bug 4 fix)
                                    await this.page.evaluate(() => {
                                        const tbody = document.querySelector('[id*="tabla"][id*="_data"]');
                                        if (tbody) {
                                            tbody.querySelectorAll('tr[data-ri]').forEach(el => el.setAttribute('data-stale', 'true'));
                                        }
                                        // Eliminar físicamente los mensajes de "no existen datos" del DOM
                                        // para que no interfieran con la detección de la nueva consulta
                                        document.querySelectorAll('.ui-messages, [id*="messages"], .ui-datatable-empty-message').forEach(el => {
                                            const txt = el.innerText.toLowerCase();
                                            if (txt.includes('no existen datos') || txt.includes('no se encontraron')) {
                                                el.remove();
                                            } else {
                                                el.setAttribute('data-stale', 'true');
                                            }
                                        });
                                    }).catch(()=>{});

                                    // Clic Estándar Único (Sincronización Estable v2.9.0)
                                    const mainSelector = 'button[id*="btnConsultar"], button[id*="btnBuscar"], #frmPrincipal\\:btnConsultar, #frmPrincipal\\:btnBuscar';
                                    await this.page.click(mainSelector, { force: true, timeout: 5000 }).catch(() => { });
                                    
                                    console.log('[SyncService] 🎯 Clic de búsqueda enviado.');
                                } catch (e) {
                                    console.warn(`[SyncService] Error en fireConsultar: ${e.message}`);
                                }
                            };

                            await fireConsultar();
                            this.alreadyAutomated = true;
                            let lastConsultarFiredAt = Date.now(); // Timestamp del último Consultar disparado

                            // --- MONITOREO INTELIGENTE UNIFICADO (Sarah 104) ---
                            if (this.isMonitorRunning) return;

                            (async () => {
                                let captchaPresent = false;
                                let captchaAlertSent = false;
                                let monitorCounter = 0;
                                const maxMonitorTime = 30; // Reducido por solicitud de usuario para mayor agilidad

                                try {
                                    this.isMonitorRunning = true;
                                    if (!this.page || this.page.isClosed()) return;

                                    console.log(`[SyncService] 🔍 Iniciando monitoreo de resultados (${maxMonitorTime}s)...`);

                                    let ghostCounter = 0;
                                    while (monitorCounter < maxMonitorTime) {
                                        if (this.isStopping || !this.page || this.page.isClosed()) break;

                                        // 0. Detección de Tabla (Prioridad Nuclear - Sarah 104)
                                        const hasData = await this.page.evaluate(() => {
                                            const table = document.querySelector('[id*="tabla"][id*="_data"]');
                                            const rows = table ? table.querySelectorAll('tr[data-ri]:not([data-stale="true"])') : [];
                                            return rows.length > 0;
                                        }).catch(() => false);

                                        if (hasData) {
                                            console.log(`[SyncService] ✅ ¡Tabla detectada (Nuclear)!`);
                                            this.isMonitorRunning = false;
                                            event.sender.send('sync-status', {
                                                step: 'TABLE_DETECTED',
                                                typeName: this.typeName,
                                                message: '¡Resultados encontrados! Iniciando procesamiento...'
                                            });
                                            return;
                                        }

                                        // 0.1 Detección de CAPTCHA Ultra-Estricta (Anti-Ghost)
                                        captchaPresent = await this.page.evaluate(() => {
                                            const frames = Array.from(document.querySelectorAll('iframe'));
                                            const isChallengeFrame = (f) => {
                                                try {
                                                    const src = f.src || '';
                                                    const title = f.title || '';
                                                    const name = f.name || '';
                                                    // Buscamos específicamente el "challenge" (el que pide resolver)
                                                    // Ignoramos el "anchor" (el badge pequeño) que a veces se queda ahí
                                                    const isRecap = src.includes('google.com/recaptcha') ||
                                                        title.toLowerCase().includes('recaptcha') ||
                                                        name.toLowerCase().includes('recaptcha');
                                                    return isRecap && (src.includes('bframe') || !src.includes('anchor'));
                                                } catch (e) { return false; }
                                            };
                                            return frames.some(f => {
                                                if (!isChallengeFrame(f)) return false;
                                                const style = window.getComputedStyle(f);
                                                return style.display !== 'none' &&
                                                    style.visibility !== 'hidden' &&
                                                    f.offsetWidth > 150 &&
                                                    f.offsetHeight > 150;
                                            });
                                        }).catch(() => false);




                                        // Re-verificar Consultar SOLO si han pasado >=30s desde el último disparo
                                        // Sincronización Estable v2.9.0: Da tiempo a Google de validar el captcha
                                        const secondsSinceLastFire = (Date.now() - lastConsultarFiredAt) / 1000;
                                        if (monitorCounter > 0 && monitorCounter % 30 === 0 && !captchaPresent && secondsSinceLastFire >= 30) {
                                            console.log(`[SyncService] 🔄 Re-intentando click Consultar (${monitorCounter}s, último hace ${secondsSinceLastFire.toFixed(0)}s)...`);
                                            await fireConsultar();
                                            lastConsultarFiredAt = Date.now();
                                        }

                                        // 0.5 Estrategia Proactiva de Refresco (Pánico a los 25s - Ajustado a frecuencia 1s)
                                        const totalStuckTime = Math.max(monitorCounter, ghostCounter);
                                        if (totalStuckTime >= 20 && !hasData) {
                                            const countdownValue = 25 - totalStuckTime;
                                            if (countdownValue > 0 && countdownValue <= 5) {
                                                console.log(`[SyncService] 🔄 Esperando respuesta de red... (${countdownValue}s restantes)...`);
                                            }
                                            if (totalStuckTime >= 25 && !captchaPresent) {
                                                console.log('[SyncService] 🔄 Reiniciando portal SRI (Hard Refresh Sarah 104 @ 25s stuck)...');
                                                this.alreadyAutomated = false;
                                                this.isMonitorRunning = false;
                                                const currentUrl = this.page.url();
                                                
                                                // Liberar bloqueo para permitir que el siguiente ciclo de setInterval tome el mando tras la carga
                                                this.isProcessingAutomation = false;

                                                await this.page.goto(currentUrl, { waitUntil: 'load', timeout: 20000 }).catch(() => { });
                                                return;
                                            }
                                        }

                                        // 2. Gestión de Alertas de Intervención
                                        if (captchaPresent) {
                                            if (!captchaAlertSent) {
                                                console.log('[SyncService] ⚠️ CAPTCHA detectado. Esperando resolución humana...');
                                                event.sender.send('sync-status', { step: 'CAPTCHA_REQUIRED', typeName: this.typeName, message: 'Control de Seguridad SRI: Por favor resuélvalo en la ventana emergente.' });
                                                captchaAlertSent = true;
                                            }
                                        } else if (captchaAlertSent) {
                                            console.log('[SyncService] ✨ CAPTCHA despejado.');
                                            event.sender.send('sync-status', { step: 'CONNECTING', typeName: this.typeName, message: 'Filtros aplicados. Esperando...' });
                                            captchaAlertSent = false;
                                        }

                                        // 3. Detección de "No existen datos" ( Sarah 104 Logic )
                                        const noDataText = await this.page.evaluate(() => {
                                            const selectors = ['.ui-messages-info', '.ui-messages-warn', '.ui-messages-error', '.ui-datatable-empty-message'];
                                            for (let s of selectors) {
                                                const el = document.querySelector(s);
                                                // Ignorar nodos que marcamos como viejos
                                                if (el && !el.hasAttribute('data-stale')) {
                                                    const txt = el.innerText.toLowerCase();
                                                    if (txt.includes('no existen datos') || txt.includes('no se encontraron') || txt.includes('menor a la fecha actual')) {
                                                        return el.innerText.trim();
                                                    }
                                                }
                                            }
                                            if (!document.querySelector('body[data-stale]')) {
                                                const txtCheck = document.body.innerText.toLowerCase();
                                                // Ensure we aren't picking up old notifications, checking standard structural container instead sometimes
                                                if (txtCheck.includes('no existen datos para los parámetros') && document.querySelector('.ui-messages-info:not([data-stale="true"])')) {
                                                    return 'No se encontraron registros.';
                                                }
                                            }
                                            return null;
                                        }).catch(() => null);

                                        if (noDataText) {
                                            console.log(`[SyncService] ℹ️ SRI: ${noDataText}`);
                                            this.sriHasNoData = true;

                                            // En lugar de detener el mundo con NO_RESULTS, activamos el raspador
                                            // para que maneje la transición al siguiente tipo o el cierre limpio.
                                            this.isMonitorRunning = false;
                                            event.sender.send('sync-status', {
                                                step: 'TABLE_DETECTED',
                                                typeName: this.typeName,
                                                message: `Consultado: No se encontraron documentos o fecha inválida.`
                                            });
                                            return;
                                        }

                                        if (!captchaPresent) {
                                            monitorCounter++;
                                            ghostCounter = 0; // Reset timer si no hay captcha
                                        } else {
                                            // Si hay captcha, el tiempo de monitoreo se pausa
                                            // Pero el ghostCounter sube para el Panic Refresh
                                            ghostCounter++;
                                            if (monitorCounter > 5) monitorCounter = 5;
                                        }

                                        await new Promise(r => setTimeout(r, 1000)); // Frecuencia de bucle 1s (Estable v2.9.0)
                                    }

                                    console.log('[SyncService] ⏳ Timeout de monitoreo. Reintentando ciclo de filtros...');
                                    this.alreadyAutomated = false;
                                    this.isMonitorRunning = false;
                                    event.sender.send('sync-status', { step: 'CONNECTING', typeName: this.typeName, message: 'La respuesta del SRI tarda demasiado. Reintentando consulta...' });

                                } catch (monitorError) {
                                    this.isMonitorRunning = false;
                                    console.error('[SyncService] Error crítico en monitor:', monitorError.message);
                                }
                            })();

                            // 4. Inyección Paginador 6000 (Opcional/Secundario)
                            (async () => {
                                try {
                                    await this.page.waitForSelector('.ui-paginator-rpp-options', { timeout: 10000 });
                                    await this.page.evaluate(() => {
                                        const sel = document.querySelector('.ui-paginator-rpp-options');
                                        if (sel && sel.value !== '6000') {
                                            let opt = Array.from(sel.options).find(o => o.value === '6000');
                                            if (!opt) { opt = new Option('6000', '6000'); sel.add(opt); }
                                            sel.value = '6000';
                                            sel.dispatchEvent(new Event('change', { bubbles: true }));
                                        }
                                    });
                                } catch (e) { }
                            })();

                        } else if (needsUpdate) {
                            this.alreadyAutomated = false;
                        }

                    } catch (e) {
                        if (this.isStopping || !this.page || this.page.isClosed()) {
                            return; // Silencio en detención voluntaria
                        }
                        console.log(`[SyncService] Error aplicando filtros: ${e.message}`);
                    } finally {
                        this.isProcessingAutomation = false;
                    }
                }
            }, 1000);

            this.browser.on('disconnected', () => {
                console.log('[SyncService] Navegador cerrado por el usuario o desconectado.');
                this.stop();
            });

            this.isSyncing = false; // Permitir que el intervalo de monitoreo inicie

        } catch (error) {
            if (this.isStopping) {
                console.log('[SyncService] Proceso detenido por el usuario. Omitiendo alerta de error.');
                return { success: false, error: 'Sincronización detenida por el usuario.' };
            }
            console.error('[SyncService] Error al iniciar sync:', error);
            const friendly = this.translateError(error);
            await this.stop();
            return { success: false, error: friendly };
        }
    }

    /**
     * Ejecuta el "Hack de 6000 items" y descarga todo lo que esté en la tabla.
     * Basado en la Estrategia "Hyper-Speed" del Núcleo de Astrobot.
     */
    async scrapeTable(event) {
        if (!this.page || this.isSyncing) return;
        this.isSyncing = true;

        try {
            // sriHasNoData check ANTES de resetear (Bug 2 fix)
            if (this.sriHasNoData) {
                console.log('[SyncService] ℹ️ Saltando espera de tabla: El SRI ya informó que no hay datos (fast-path).');
                const folderName_fp = `${this.year}_${this.month}`;
                const downloadBaseDir_fp = path.join('C:\\sistemas\\SRI_Descargas', this.ruc, String(this.year), folderName_fp);
                if (!fs.existsSync(downloadBaseDir_fp)) fs.mkdirSync(downloadBaseDir_fp, { recursive: true });
                this.sriHasNoData = false;
                return await this.handlePhaseCompletion(0, 0, 0, event, downloadBaseDir_fp);
            }
            this.sriHasNoData = false;
            const folderName = `${this.year}_${this.month}`;
            const downloadBaseDir = path.join('C:\\sistemas\\SRI_Descargas', this.ruc, String(this.year), folderName);
            const xmlFolder = path.join(downloadBaseDir, this.typeName, 'XML');

            // Se mantiene la creación del directorio base (mes) ya que contendrá el reporte Excel consolidado.
            if (!fs.existsSync(downloadBaseDir)) fs.mkdirSync(downloadBaseDir, { recursive: true });
            // NOTA: xmlFolder ya no se crea proactivamente aquí para evitar carpetas vacías si no hay datos.

            event.sender.send('sync-status', { step: 'SCRAPING', typeName: this.typeName, message: 'Aplicando optimización de tabla...' });

            // 1. Gestión de Paginador (Habilitar 6000 en ambos modos para Máxima Velocidad)
            try {
                await this.page.evaluate(() => {
                    const select = document.querySelector('.ui-paginator-rpp-options') ||
                        document.querySelector('select[id*="tablaCompRecibidos_rpp"]') ||
                        document.querySelector('select[id*="tablaCompEmitidos_rpp"]');
                    if (!select) return;
                    
                    let opt = Array.from(select.options).find(o => o.value === '6000');
                    if (!opt) {
                        opt = document.createElement('option');
                        opt.value = '6000'; opt.text = '6000';
                        select.add(opt);
                    }
                });
            } catch(e) {}


            // 2. Seleccionar 6000 (Opcional - No bloqueante)
            if (this.mode === 'RECIBIDOS' || this.mode === 'EMITIDOS') {
                try {
                    const paginatorSelector = '.ui-paginator-rpp-options, select[id*="tablaCompRecibidos_rpp"], select[id*="tablaCompEmitidos_rpp"]';
                    const hasPaginator = await this.page.isVisible(paginatorSelector, { timeout: 2000 }).catch(() => false);
                    if (hasPaginator) {
                        await this.page.selectOption(paginatorSelector, '6000', { timeout: 3000 });
                        await this.page.waitForTimeout(4500); // Aumentado para dar tiempo al SRI de responder con todos los registros
                    }
                } catch (e) {
                    console.warn('[SyncService] Ajuste de paginador omitido:', e.message);
                }
            }

            // 3. Extraer Data Crítica (Lógica Quirúrgica del Núcleo Astrobot)
            try {
                if (this.sriHasNoData) {
                    console.log('[SyncService] ℹ️ Saltando espera de tabla: El SRI ya informó que no hay datos.');
                    return await this.handlePhaseCompletion(0, 0, 0, event, downloadBaseDir);
                }

                console.log('[SyncService] 🔎 Esperando renderización completa de resultados...');

                // Raza robusta (BCR Nuclear Selectors)
                const result = await Promise.race([
                    this.page.waitForSelector('[id*="tabla"][id*="_data"] tr[data-ri]:not([data-stale="true"])', { timeout: 20000 }).then(() => 'DATA'),
                    this.page.waitForFunction(() => {
                        // Bug 3 fix: Filtrar mensajes stale para no detectar mensajes del día anterior
                        const selectors = ['.ui-messages-info', '.ui-messages-warn', '.ui-messages-error', '.ui-datatable-empty-message'];
                        for (const sel of selectors) {
                            const el = document.querySelector(sel);
                            if (el && !el.hasAttribute('data-stale')) {
                                const txt = el.innerText.toLowerCase();
                                if (txt.includes('no existen datos') || txt.includes('no se encontraron') || txt.includes('menor a la fecha actual')) {
                                    return true;
                                }
                            }
                        }
                        return false;
                    }, { timeout: 20000 }).then(() => 'EMPTY')
                ]);

                console.log(`[SyncService] 🏁 Carrera de carga terminada: ${result}`);
                if (result === 'EMPTY') {
                    return await this.handlePhaseCompletion(0, 0, 0, event, downloadBaseDir);
                }

                // --- PROTECCIÓN ANTE CARGAS PARCIALES (Sarah 104 Stability) ---
                // Detectar cuántos registros espera el SRI (ej: "(1 de 69)")
                const totalExpected = await this.page.evaluate(() => {
                    const paginator = document.querySelector('.ui-paginator-current');
                    if (paginator) {
                        const m = paginator.innerText.match(/de\s+(\d+)/i) || paginator.innerText.match(/of\s+(\d+)/i);
                        return m ? parseInt(m[1]) : null;
                    }
                    return null;
                });

                console.log(`[SyncService] 📊 Registros esperados según portal: ${totalExpected || 'Desconocido'}`);

                let prevCount = 0;
                let stableCycles = 0;
                const maxStabilityWait = 15; // 15 segundos extra de paciencia

                for (let s = 0; s < maxStabilityWait; s++) {
                    const currentCount = await this.page.locator('[id*="tabla"][id*="_data"] tr[data-ri]').count();

                    if (totalExpected && currentCount >= totalExpected) {
                        console.log(`[SyncService] ✅ Se alcanzó el total esperado de ${totalExpected} registros.`);
                        break;
                    }

                    if (currentCount > 0 && currentCount === prevCount) {
                        stableCycles++;
                        // Incrementar ciclos de estabilidad requeridos para evitar cortes prematuros
                        const requiredCycles = 6; 
                        if (stableCycles >= requiredCycles) { 
                            console.log(`[SyncService] ⚖️ Tabla estabilizada en ${currentCount} registros tras ${requiredCycles} ciclos.`);
                            break;
                        }
                    } else {
                        stableCycles = 0;
                    }
                    prevCount = currentCount;
                    await this.page.waitForTimeout(500); // Normalizar el timeout a 500ms para ambos modos
                }

                await this.page.waitForTimeout(1000);
            } catch (e) {
                console.warn('[SyncService] ⚠️ Timeout o error esperando carga completa:', e.message);
                // Si hubo timeout pero el monitoreo inteligente detectó datos, intentar seguir
                const forceCheck = await this.page.locator('[id*="tabla"][id*="_data"] tr[data-ri]').count().catch(() => 0);
                if (forceCheck === 0) {
                    console.warn('[SyncService] ℹ️ No se detectaron documentos tras el timeout. Tratando como fase vacía.');
                    return await this.handlePhaseCompletion(0, 0, 0, event, downloadBaseDir);
                }
            }

            // Super Scraper Logic (Sarah 104 Standard - Nuclear Selectors)
            const getSuperRows = async () => {
                return await this.page.evaluate((mode) => {
                    const table = document.querySelector('[id*="tabla"][id*="_data"]');
                    const rows = table ? Array.from(table.querySelectorAll('tr[data-ri]')) : [];
                    return rows.map(row => {
                        // Nuclear detection (Astrobot style)
                        let xmlBtn = row.querySelector('a[id*="xml"], a[id*="Xml"], a[id*="XML"], a[id*="lnkXml"], a[title*="XML"], a[title*="xml"]') ||
                            Array.from(row.querySelectorAll('a, button, input')).find(el => {
                                const html = el.outerHTML.toLowerCase();
                                return (html.includes('xml') || html.includes('download') || html.includes('descargar')) && !html.includes('pdf') && !html.includes('ride');
                            });

                        // Fallback EXCLUSIVO para EMITIDOS: El link de detalles es la propia Clave de Acceso (link azul)
                        if (!xmlBtn && mode === 'EMITIDOS') {
                            const cells = Array.from(row.querySelectorAll('td'));
                            const linkWithClave = Array.from(row.querySelectorAll('a')).find(a => a.innerText.trim().match(/^\d{49}$/));
                            if (linkWithClave) {
                                xmlBtn = linkWithClave;
                            }
                        }

                        const cells = row.querySelectorAll('td');
                        let claveArr = [];
                        for (let cell of cells) {
                            const text = cell.innerText.trim();
                            if (text.match(/^\d{49}$/) || (text.length >= 37 && text.match(/^\d+$/))) {
                                claveArr.push(text);
                            }
                        }
                        const autorizacion = cells[3]?.innerText.trim(); // Standard column
                        const clave = autorizacion && autorizacion.match(/^\d+$/) ? autorizacion : (claveArr.length > 0 ? claveArr[0] : '');

                        if (xmlBtn && clave) {
                            let btnId = xmlBtn.id;
                            if (!btnId) {
                                const ri = row.dataset.ri || '0';
                                btnId = xmlBtn.getAttribute('name') || `btn_extracted_${ri}_${Math.floor(Math.random()*10000)}`;
                                xmlBtn.setAttribute('id', btnId);
                            }
                            return { id: btnId, clave, ri: row.dataset.ri || '0' };
                        }
                        return null;
                    }).filter(i => i !== null);
                }, this.mode);
            };

            let extractionData = await getSuperRows();
            console.log(`[SyncService] Escaneo completado: ${extractionData.length} documentos detectados.`);

            // 3.5 Recolección de Identidad de sesión (Sarah 104 - Deep Identity)
            const cookies = await this.page.context().cookies();
            const cookieString = cookies.map(c => `${c.name}=${c.value}`).join('; ');
            let currentUrl = this.page.url();
            const userAgent = await this.page.evaluate(() => navigator.userAgent);
            let viewState = await this.page.inputValue('[name="javax.faces.ViewState"]').catch(() => null);

            if (!viewState) {
                console.error('[SyncService] ViewState faltante. Intentando rescate...');
                viewState = await this.page.evaluate(() => document.querySelector('[name="javax.faces.ViewState"]')?.value);
            }

            console.log(`[SyncService] 🛡️ Iniciando descarga robusta de ${extractionData.length} registros...`);

            const uniqueExtractionData = [];
            const seenClavesList = new Set();
            for (const item of extractionData) {
                if (!seenClavesList.has(item.clave)) {
                    seenClavesList.add(item.clave);
                    uniqueExtractionData.push(item);
                }
            }

            if (uniqueExtractionData.length > 0 && !fs.existsSync(xmlFolder)) {
                fs.mkdirSync(xmlFolder, { recursive: true });
            }

            // 1. Pre-análisis (Sarah 104 - Revertido a Estándar 2.8)
            const missingItems = [];
            const presentItems = [];
            for (const item of uniqueExtractionData) {
                const filePath = path.join(xmlFolder, `${item.clave}.xml`);
                let isPresent = false;

                if (fs.existsSync(filePath)) {
                    try {
                        const fileStats = fs.statSync(filePath);
                        // v2.8.11: No basta con el tamaño (errores HTML pueden pesar +80KB)
                        if (fileStats.size > 500) {
                            // Leemos el inicio para verificar que sea XML
                            const fd = fs.openSync(filePath, 'r');
                            const buffer = Buffer.alloc(100);
                            fs.readSync(fd, buffer, 0, 100, 0);
                            fs.closeSync(fd);
                            const head = buffer.toString('utf8').toLowerCase();

                            if (head.includes('<?xml') || head.includes('<factura') || head.includes('<comprobante') || head.includes('<autorizacion')) {
                                isPresent = true;
                            } else {
                                console.log(`[SyncService] ⚠️ Archivo existente ${item.clave}.xml es BASURA HTML/SRI. Forzando re-descarga.`);
                                isPresent = false;
                            }
                        } else {
                            console.log(`[SyncService] ⚠️ Detectado archivo incompleto (${fileStats.size} bytes) para ${item.clave}. Se re-descargará.`);
                            isPresent = false;
                        }
                    } catch (e) {
                        isPresent = false;
                    }
                }

                if (isPresent) {
                    presentItems.push(item);
                } else {
                    missingItems.push(item);
                }
            }

            console.log(`[SyncService] Estado de carpeta para ${this.typeName}: ${presentItems.length} presentes, ${missingItems.length} faltantes de un total de ${uniqueExtractionData.length}.`);

            event.sender.send('sync-status', {
                step: 'DOWNLOADING',
                typeName: this.typeName,
                message: `Analizando: ${presentItems.length} en PC, descargando ${missingItems.length} faltantes...`,
                total: uniqueExtractionData.length,
                presentCount: presentItems.length,
                missingCount: missingItems.length
            });

            // --- INYECCIÓN VISUAL DE "DESCARGADOS" AL PORTAL (CIRO DOCS STYLE) ---
            if (presentItems.length > 0) {
                try {
                    await this.page.evaluate((claves) => {
                        const table = document.getElementById('frmPrincipal:tablaCompRecibidos_data');
                        if (!table) return;
                        const rows = table.querySelectorAll('tr');
                        for (const row of rows) {
                            for (const clave of claves) {
                                if (row.innerText.includes(clave)) {
                                    const firstCell = row.cells[0];
                                    if (firstCell && !firstCell.querySelector('.ciro-check-badge')) {
                                        const originalText = firstCell.innerText.trim();
                                        firstCell.innerHTML = `
                                            <div class="ciro-check-badge" style="display: flex; flex-direction: column; align-items: center; justify-content: center; background: #ecfdf5; border: 1px solid #10B981; border-radius: 4px; padding: 2px; min-width: 30px; box-shadow: 0 1px 3px rgba(16,185,129,0.2);">
                                                <span style="color: #10B981; font-size: 12px; line-height: 1;">✅</span>
                                                <span style="color: #059669; font-size: 10px; font-weight: 900; margin-top: 1px;">${originalText}</span>
                                            </div>`;
                                    }
                                }
                            }
                        }
                    }, presentItems.map(i => i.clave));
                } catch (e) {
                    console.warn('[SyncService] No se pudo inyectar UI visual de "Descargado":', e.message);
                }
            }

            let downloaded = 0;
            let skipped = presentItems.length;
            const total = uniqueExtractionData.length;

            // --- Validación de Integridad (Estándar 2.8.11 - Anti-HTML-Trash) ---
            const validateXml = (data) => {
                if (!data) return { valid: false, reason: 'Sin datos' };
                const str = data.toString('utf8').trim();

                // 1. Detectar Bloqueos/Sesión
                if (str.includes('ha superado el número máximo')) return { valid: false, reason: 'SRI BLOQUEO: Límite de descargas superado (Portal saturado)' };
                if (str.includes('ERROR DE SESION') || str.includes('Sesion caducada')) return { valid: false, reason: 'SESION EXPIRADA: Debes re-iniciar sesión' };

                // 2. DETECTOR NUCLEAR DE BASURA HTML (Sarah 104 - Fix v2.8.11)
                // Algunos errores del SRI pesan +80KB y son páginas HTML completas.
                if (str.startsWith('<!DOCTYPE html') || str.includes('<html') || str.includes('<body')) {
                    console.warn(`[SyncService] 🛑 Basura HTML detectada (${str.length} bytes). El SRI devolvió una página web en lugar del XML.`);
                    return { valid: false, reason: 'RESPUESTA SRI CORRUPTA (HTML en lugar de XML)' };
                }

                // 3. Tamaño mínimo: Un XML real del SRI mide al menos 500-600 bytes. 
                // Los errores cortos del portal suelen medir 392 bytes.
                if (str.length < 500) {
                    console.warn(`[SyncService] 🔍 Diagnóstico Integridad: Recibidos ${str.length} bytes. Posible página de error SRI.`);
                    return { valid: false, reason: `RESPUESTA INVÁLIDA DEL SRI (Muy pequeño: ${str.length} bytes)` };
                }

                // 4. Validación de estructura XML básica
                if (!str.startsWith('<?xml') && !str.includes('<factura') && !str.includes('<comprobante')) {
                    // Si no empieza por XML ni tiene tags conocidos, sospechamos
                    console.warn(`[SyncService] 🔍 Contenido sospechoso: no parece XML válido.`);
                    return { valid: false, reason: 'ESTRUCTURA XML NO RECONOCIDA' };
                }

                return { valid: true };
            };

            const soap = new SoapService(this.ruc);
            const concurrency = 8;
            const portalConcurrency = 4; // Paralelo moderado para modo portal (anti-bloqueo)
            let processed = 0;

            // Determinar si el periodo es antiguo (Sarah 104 - Hybrid Strategy)
            if (this.mode === 'EMITIDOS') {
                console.log(`[SyncService] 🤖 Modo EMITIDOS: Generando XMLs Sintéticos con Descarga Estable (Concurrencia 1)...`);
                const XmlSintetico = require('./XmlSintetico');

                const currentUrl = this.page.url();
                const cookies = await this.page.context().cookies();
                const cookieString = cookies.map(c => `${c.name}=${c.value}`).join('; ');

                const extractionTasks = [];
                const concurrencyLimit = 1; // Sincronización Estable (v3.2.2): El Modo Turbo x3 causaba duplicados por colisión de ViewState. Se vuelve a secuencial por seguridad de datos.

                const extractItem = async (item, idx) => {
                    if (this.isStopping) return;
                    console.log(`[SyncService] 🤖 Descargando ${idx + 1}/${uniqueExtractionData.length}: ${item.clave.substring(0, 12)}...`);

                    const filePath = path.join(xmlFolder, `${item.clave}.xml`);
                    if (fs.existsSync(filePath)) {
                        try {
                            const content = fs.readFileSync(filePath, 'utf8');
                            if (fs.statSync(filePath).size > 500 && !content.includes('undefined')) {
                                processed++; downloaded++; this.allDownloadedClaves.add(item.clave);
                                event.sender.send('sync-status', { step: 'PROGRESS', current: processed, total, clave: item.clave, typeName: this.typeName, state: 'EXISTENTE' });
                                return;
                            } else {
                                console.log(`[SyncService] 🔄 Detectado XML corrupto (con 'undefined') o vacío para ${item.clave}. Se re-descargará.`);
                            }
                        } catch (e) { }
                    }

                    event.sender.send('sync-status', {
                        step: 'PROGRESS', current: processed + 1, total, clave: item.clave, typeName: this.typeName, state: 'EXTRAYENDO UI'
                    });

                    try {
                        let data = null;
                        let retries = 3;
                        while (retries > 0) {
                            try {
                            data = await this.page.evaluate(async (args) => {
                                const { btnId, cookieStr, urlStr, codDoc, clave } = args;
                                
                                const liveVsInput = document.querySelector('input[name="javax.faces.ViewState"]');
                                const vs = liveVsInput ? liveVsInput.value : args.vs;

                                // Si el btnId no está en el DOM, buscar la fila por clave o data-ri
                                let targetBtnId = btnId;
                                const table = document.querySelector('[id*="tabla"][id*="_data"]');
                                if (table) {
                                    const rows = Array.from(table.querySelectorAll('tr[data-ri]'));
                                    const matchingRow = rows.find(r => r.innerText.includes(clave));
                                    if (matchingRow) {
                                        const a = matchingRow.querySelector('a');
                                        if (a && a.id) targetBtnId = a.id;
                                    }
                                }

                                const PANEL_MAP = {
                                    '01': "form-detalle-factura:panel-detalle-factura",
                                    '02': "form-detalle-liquidacionCompra:panel-detalle-liquidacionCompra",
                                    '03': "form-detalle-liquidacionCompra:panel-detalle-liquidacionCompra",
                                    '04': "form-detalle-nota-credito:panel-detalle-nota-credito",
                                    '05': "form-detalle-nota-debito:panel-detalle-nota-debito",
                                    '06': "form-detalle-guia-remision:panel-detalle-guia-remision",
                                    '07': "form-detalle-comprobante-retencion:panel-detalle-comprobante-retencion"
                                };
                                const panelId = PANEL_MAP[codDoc] || PANEL_MAP['01'];
                                
                                const controller = new AbortController();
                                const timeoutId = setTimeout(() => controller.abort(), 12000); 

                                try {
                                    const bodyParams = new URLSearchParams();
                                    bodyParams.append("javax.faces.partial.ajax", "true");
                                    bodyParams.append("javax.faces.source", targetBtnId);
                                    bodyParams.append("javax.faces.partial.execute", targetBtnId);
                                    bodyParams.append("javax.faces.partial.render", panelId);
                                    bodyParams.append(targetBtnId, targetBtnId);
                                    bodyParams.append("frmPrincipal", "frmPrincipal");
                                    bodyParams.append("javax.faces.ViewState", vs);

                                    const targetFetchUrl = urlStr.includes('menu.jsf') ? urlStr.replace('menu.jsf', 'recuperarComprobantes.jsf') : location.href;

                                    const res = await fetch(targetFetchUrl, { 
                                        method: 'POST', 
                                        headers: { 'Content-Type': 'application/x-www-form-urlencoded; charset=UTF-8', 'Faces-Request': 'partial/ajax', 'X-Requested-With': 'XMLHttpRequest' }, 
                                        body: bodyParams.toString(),
                                        signal: controller.signal
                                    });
                                    clearTimeout(timeoutId);
                                    
                                    if (!res.ok) return null;
                                    const resText = await res.text();
                                    if (resText.includes('ERROR DE SESION')) return { error: 'SESIÓN_CADUCADA' };

                                    const vsMatch = resText.match(/<update id="[^"]*javax\.faces\.ViewState[^"]*"><\!\[CDATA\[([\s\S]*?)\]\]><\/update>/i);
                                    if (vsMatch && vsMatch[1]) {
                                        document.querySelectorAll('input[name="javax.faces.ViewState"]').forEach(input => input.value = vsMatch[1].trim());
                                    }

                                    const panelRegexBase = panelId.split(':')[0] || 'form-detalle-factura';
                                    const panelRgx = new RegExp(`update id="[^"]*${panelRegexBase}[^"]*"><\\!\\[CDATA\\[([\\s\\S]*?)\\]\\]>`);
                                    
                                    const cdataMatch = resText.match(panelRgx) || resText.match(/<update id="[^"]*panel[^"]*"><\!\[CDATA\[([\s\S]*?)\]\]><\/update>/i);
                                    
                                    if (!cdataMatch) return { error: 'NO_PANEL_MATCH' };
                                    
                                    const htmlContent = cdataMatch[1];
                                    const div = document.createElement('div');
                                    div.innerHTML = htmlContent;
                                    
                                    const info = {};
                                    div.querySelectorAll('table.formulario tr').forEach(row => {
                                        const lbl = row.querySelector('td.formulario-label label')?.innerText.replace(':', '').trim();
                                        const val = (row.querySelector('td.middle label') || row.querySelector('td:nth-child(2) label'))?.innerText.trim();
                                        if (lbl) info[lbl] = val || '';
                                    });

                                    const extTable = (idPart) => {
                                        const t = div.querySelector(`table[id*="${idPart}"]`);
                                        return Array.from(t?.querySelectorAll('tbody.rf-dt-b tr, tbody tr') || []).map(r => Array.from(r.querySelectorAll('td.rf-dt-c, td')).map(c => c.innerText.trim())).filter(r => r.length > 0);
                                    };

                                    return { 
                                        infoGral: info, 
                                        detalles: extTable('tabla-detalles') || extTable('tablaDetalle'), 
                                        impuestos: extTable('tabla-totales') || extTable('tablaImpuestos'), 
                                        retenciones: extTable('tabla-impuestos-comprobante-retencion')
                                    };
                                } catch (e) {
                                    return { error: 'TIMEOUT_SRI' };
                                }
                            }, { 
                                btnId: item.id, 
                                cookieStr: cookieString, 
                                urlStr: currentUrl, 
                                vs: await this.page.inputValue('[name="javax.faces.ViewState"]').catch(()=>'NO_VS'),
                                codDoc: item.clave.substring(8, 10),
                                clave: item.clave
                            });
                            
                            if (data && !data.error && data.infoGral && Object.keys(data.infoGral).length > 0) break; // Éxito
                            if (data && data.error === 'SESIÓN_CADUCADA') break;
                            
                        } catch (err) {
                            if (err.message === 'SESIÓN_CADUCADA') break;
                        }
                        
                        retries--;
                        if (retries > 0) {
                            console.log(`[SyncService] ⚠️ Reintentando extracción para ${item.clave}... (Quedan ${retries} intentos)`);
                            await new Promise(r => setTimeout(r, 1500));
                        }
                    }

                        if (data && data.error === 'SESIÓN_CADUCADA') {
                            console.log(`[SyncService] ⛽ Sesión caducada en EMITIDOS. Abortando batch para re-login.`);
                            this.alreadyAutomated = false;
                            this.sriHasNoData = false;
                            throw new Error('SESIÓN_CADUCADA');
                        }

                        // --- FALLBACK CLIC FÍSICO UI (Playwright DOM Click) ---
                        if ((!data || !data.infoGral || Object.keys(data.infoGral).length === 0) && this.page && !this.page.isClosed()) {
                            console.log(`[SyncService] 🔄 Aplicando Fallback Clic Físico UI para ${item.clave}...`);
                            try {
                                const clicked = await this.page.evaluate((targetClave) => {
                                    const table = document.querySelector('[id*="tabla"][id*="_data"]');
                                    if (!table) return false;
                                    const rows = Array.from(table.querySelectorAll('tr[data-ri]'));
                                    const matchingRow = rows.find(r => r.innerText.includes(targetClave));
                                    if (matchingRow) {
                                        const link = matchingRow.querySelector('a');
                                        if (link) { link.click(); return true; }
                                    }
                                    return false;
                                }, item.clave);

                                if (clicked) {
                                    await this.page.waitForTimeout(1500);
                                    const domData = await this.page.evaluate(() => {
                                        const info = {};
                                        document.querySelectorAll('table.formulario tr').forEach(row => {
                                            const lbl = row.querySelector('td.formulario-label label')?.innerText.replace(':', '').trim();
                                            const val = (row.querySelector('td.middle label') || row.querySelector('td:nth-child(2) label'))?.innerText.trim();
                                            if (lbl) info[lbl] = val || '';
                                        });

                                        const extTable = (idPart) => {
                                            const t = document.querySelector(`table[id*="${idPart}"]`);
                                            return Array.from(t?.querySelectorAll('tbody.rf-dt-b tr, tbody tr') || [])
                                                .map(r => Array.from(r.querySelectorAll('td.rf-dt-c, td')).map(c => c.innerText.trim()))
                                                .filter(r => r.length > 0);
                                        };

                                        return {
                                            infoGral: info,
                                            detalles: extTable('tabla-detalles') || extTable('tablaDetalle'),
                                            impuestos: extTable('tabla-totales') || extTable('tablaImpuestos'),
                                            retenciones: extTable('tabla-impuestos-comprobante-retencion')
                                        };
                                    });

                                    if (domData && domData.infoGral && Object.keys(domData.infoGral).length > 0) {
                                        data = domData;
                                    }

                                    // Cerrar diálogo emergente
                                    await this.page.evaluate(() => {
                                        const closeBtn = document.querySelector('button[id*="btnCerrar"], a.ui-dialog-titlebar-close, input[value*="Cerrar"]');
                                        if (closeBtn) closeBtn.click();
                                    }).catch(() => {});
                                    await this.page.waitForTimeout(500);
                                }
                            } catch (fallbackErr) {
                                console.warn(`[SyncService] Fallback Clic Físico falló para ${item.clave}:`, fallbackErr.message);
                            }
                        }

                        if (data && data.infoGral) {
                            const syntheticXml = XmlSintetico.generateXml(data, item.clave);
                            fs.writeFileSync(filePath, Buffer.from(syntheticXml, 'utf8'));
                            console.log(`[SyncService] ✅ XML Sintético Guardado: ${item.clave}.xml en: ${filePath}`);
                            downloaded++;
                            this.allDownloadedClaves.add(item.clave);
                            
                            // Checkmark UI
                            await this.page.evaluate((clave) => {
                                const table = document.querySelector('[id*="tabla"][id*="_data"]');
                                if (!table) return;
                                for (const row of table.querySelectorAll('tr')) {
                                    if (row.innerText.includes(clave)) {
                                        const cell = row.cells[0];
                                        if (cell && !cell.querySelector('.ciro-check-badge')) {
                                            const txt = cell.innerText.trim();
                                            cell.innerHTML = `<div class="ciro-check-badge" style="display:flex;flex-direction:column;align-items:center;background:#ecfdf5;border:1px solid #10B981;border-radius:4px;padding:2px;"><span style="color:#10B981;font-size:12px;">✅</span><span style="color:#059669;font-size:10px;">${txt}</span></div>`;
                                        }
                                    }
                                }
                            }, item.clave).catch(() => {});
                        } else {
                            console.warn(`[SyncService] ⚠️ Falló la extracción de datos UI para: ${item.clave}`);
                            this.globalFailedClaves.push({ clave: item.clave, motivo: 'FALLO_EXTRACCION_UI', tipo: this.typeName });
                        }
                    } catch (err) {
                        if (err.message === 'SESIÓN_CADUCADA') throw err;
                        console.error(`[SyncService] Error extrayendo XML sintético ${item.clave}:`, err.message);
                    }
                    processed++;
                };

                for (let i = 0; i < uniqueExtractionData.length; i += concurrencyLimit) {
                    if (this.isStopping) break;
                    const batch = uniqueExtractionData.slice(i, i + concurrencyLimit).map((item, bIdx) => extractItem(item, i + bIdx));
                    try {
                        await Promise.all(batch);
                    } catch (e) {
                        if (e.message === 'SESIÓN_CADUCADA') {
                            await this.page.reload({ waitUntil: 'domcontentloaded' }).catch(() => { });
                            await this.page.waitForTimeout(2000);
                            return; // Salir y dejar que el ciclo central re-procese
                        }
                    }
                    await new Promise(r => setTimeout(r, 600)); // Delay de cortesía para el SRI
                }
            } else {
                // Determinar si el periodo es antiguo (Sarah 104 - Hybrid Strategy para Recibidos)
                // Lógica actualizada: SOAP domina hasta por los últimos 35 días. Más allá, va por Portal.
                const targetDate = new Date(this.year, this.month - 1, 1);
                const now = new Date();
                const diffDays = (now - targetDate) / (1000 * 60 * 60 * 24);
                const isOldPeriod = diffDays > 35;

            if (isOldPeriod) {
                console.log(`[SyncService] 📜 Periodo Antiguo detectado (${this.month}/${this.year}). Usando Modo Portal (Estable).`);
                event.sender.send('sync-status', { step: 'SCRAPING', typeName: this.typeName, message: 'Periodo histórico: Usando descarga vía Portal SRI...' });

                // --- MODO PORTAL NATIVO PLAYWRIGHT (Anti-ViewState-Invalidation) ---
                let consecutivePortalFailures = 0; // Detector de fallo masivo SRI (500/503 sistémico)
                const MAX_CONSECUTIVE_FAILURES = 5; // Si 5 seguidos fallan con 500/503, el SRI tiene problemas

                for (let i = 0; i < uniqueExtractionData.length; i++) {
                    // DETECTOR MASIVO: Si el SRI está caído, avisar y parar antes de reintentar 275 veces
                    if (consecutivePortalFailures >= MAX_CONSECUTIVE_FAILURES) {
                        const errMsg = `⚠️ El servidor del SRI devuelve errores 500/503 al descargar comprobantes del período ${this.month}/${this.year}. El portal carga pero el servicio de descarga falla. Intente más tarde.`;
                        console.error(`[SyncService] 🛑 Fallo masivo detectado: ${consecutivePortalFailures} documentos seguidos con error 500/503.`);
                        event.sender.send('sync-status', {
                            step: 'ERROR',
                            typeName: this.typeName,
                            message: errMsg
                        });
                        this.massiveDownloadError = errMsg; // Flag sin stop() para no matar otras fases
                        break; // Salir del loop limpiamente
                    }
                    if (this.isStopping) break;
                    const item = uniqueExtractionData[i];
                    const filePath = path.join(xmlFolder, `${item.clave}.xml`);

                    // Skip si ya existe y es válido
                    if (fs.existsSync(filePath)) {
                        try {
                            const stats = fs.statSync(filePath);
                            if (stats.size > 500) {
                                // v2.8.15: Los existentes válidos cuentan como éxito para el reporte final
                                processed++;
                                downloaded++;
                                this.allDownloadedClaves.add(item.clave);
                                event.sender.send('sync-status', { step: 'PROGRESS', current: processed, total, clave: item.clave, typeName: this.typeName, state: 'EXISTENTE' });
                                continue;
                            }
                        } catch (e) { }
                    }

                    let attempt = 0;
                    const maxAttempts = 4; // +1 para el intento post-recuperación de sesión
                    let success = false;
                    let portalHttp500Count = 0; // Contador de errores 500/503 consecutivos del portal

                    while (attempt < maxAttempts && !success && !this.isStopping) {
                        try {
                            if (attempt > 0) {
                                // Si hay 500/503 masivos en el portal, reducir espera e ir rápido al SOAP fallback
                                const waitMs = portalHttp500Count > 1 ? 500 : (1500 * attempt);
                                console.log(`[SyncService] 🔄 [PORTAL-REINTENTO ${attempt}/${maxAttempts}] ${item.clave.substring(0, 10)}...`);
                                await new Promise(r => setTimeout(r, waitMs));
                            }

                            event.sender.send('sync-status', {
                                step: 'PROGRESS',
                                current: processed + 1,
                                total,
                                clave: item.clave,
                                typeName: this.typeName,
                                state: attempt > 0 ? `REINTENTANDO (${attempt})` : 'DESCARGANDO'
                            });

                            // ═══════════════════════════════════════════════════════════
                            // MÉTODO XML MANAGER: fetch() dentro del contexto del browser
                            // Igual que un content script: usa cookies same-origin automáticamente
                            // y lee/actualiza ViewState del DOM en tiempo real.
                            // ═══════════════════════════════════════════════════════════
                            let xmlBuffer = null;

                            try {
                                const result = await this.page.evaluate(async (args) => {
                                    const { btnId, fetchUrl } = args;

                                    // 1. Leer ViewState del DOM (siempre fresco, como XML Manager)
                                    const viewStateEl = document.querySelector('input[name="javax.faces.ViewState"]');
                                    if (!viewStateEl) return { error: 'NO_VIEWSTATE' };

                                    const viewStateValue = viewStateEl.value;

                                    // 2. Construir params JSF — igual que el formulario original
                                    const params = new URLSearchParams();
                                    params.append('frmPrincipal', 'frmPrincipal');
                                    params.append('javax.faces.ViewState', viewStateValue);
                                    params.append(btnId, btnId);

                                    // 3. fetch con credentials:'same-origin' — el browser maneja cookies automáticamente
                                    const response = await fetch(fetchUrl, {
                                        method: 'POST',
                                        headers: {
                                            'Content-Type': 'application/x-www-form-urlencoded',
                                            'Referer': fetchUrl
                                        },
                                        body: params.toString(),
                                        credentials: 'same-origin'
                                    });

                                    if (!response.ok) return { error: `HTTP_${response.status}` };

                                    // 4. Leer respuesta como bytes (puede ser XML o HTML de error)
                                    const arrayBuffer = await response.arrayBuffer();
                                    const bytes = Array.from(new Uint8Array(arrayBuffer));

                                    // 5. CLAVE XML MANAGER: Actualizar ViewState en el DOM tras cada respuesta
                                    // La respuesta JSF puede incluir un nuevo ViewState — lo escribimos al DOM
                                    // para que el siguiente fetch lo use automáticamente.
                                    const responseText = new TextDecoder().decode(new Uint8Array(bytes));
                                    const vsMatch = responseText.match(/id="javax\.faces\.ViewState"><\!\[CDATA\[(.*?)\]\]>/);
                                    if (vsMatch && vsMatch[1]) {
                                        document.querySelectorAll('input[name="javax.faces.ViewState"]')
                                            .forEach(el => el.value = vsMatch[1]);
                                    }

                                    return { bytes, size: bytes.length };
                                }, { btnId: item.id, fetchUrl: currentUrl });

                                if (result && result.bytes) {
                                    xmlBuffer = Buffer.from(result.bytes);
                                } else if (result && result.error) {
                                    throw new Error(`page.evaluate fetch: ${result.error}`);
                                }
                            } catch (evalErr) {
                                // FALLBACK: axios con ViewState y cookies extraídos manualmente
                                const is5xx = evalErr.message.includes('HTTP_500') || evalErr.message.includes('HTTP_503');
                                if (is5xx) portalHttp500Count++;
                                console.warn(`[SyncService] ⚠️ Eval-fetch falló para ${item.clave.substring(0, 10)}: ${evalErr.message}. Usando axios fallback...`);
                                try {
                                    const fbViewState = await this.page.inputValue('[name="javax.faces.ViewState"]').catch(() => viewState);
                                    if (fbViewState) viewState = fbViewState;
                                    const fbCookies = await this.page.context().cookies();
                                    const fbCookieStr = fbCookies.map(c => `${c.name}=${c.value}`).join('; ');

                                    const fbParams = new URLSearchParams();
                                    fbParams.append('frmPrincipal', 'frmPrincipal');
                                    fbParams.append('javax.faces.ViewState', fbViewState);
                                    fbParams.append(item.id, item.id);

                                    const fbRes = await axios.post(currentUrl, fbParams, {
                                        headers: {
                                            'Content-Type': 'application/x-www-form-urlencoded',
                                            'Cookie': fbCookieStr,
                                            'User-Agent': userAgent,
                                            'Referer': currentUrl
                                        },
                                        responseType: 'arraybuffer',
                                        timeout: 20000
                                    });
                                    xmlBuffer = Buffer.from(fbRes.data);
                                } catch (axiosErr) {
                                    console.error(`[SyncService] Axios fallback también falló: ${axiosErr.message}`);
                                }
                            }

                            // Validar y guardar
                            if (xmlBuffer) {
                                const check = validateXml(xmlBuffer);
                                if (check.valid) {
                                    fs.writeFileSync(filePath, xmlBuffer);
                                    downloaded++;
                                    this.allDownloadedClaves.add(item.clave);
                                    success = true;
                                    console.log(`[SyncService] ✅ Portal OK: ${item.clave.substring(0, 10)}...`);

                                    try {
                                        await this.page.evaluate((clave) => {
                                            const injectBadge = (targetClave) => {
                                                const table = document.getElementById('frmPrincipal:tablaCompRecibidos_data');
                                                if (!table) return;
                                                const rows = table.querySelectorAll('tr');
                                                for (const row of rows) {
                                                    if (row.innerText.includes(targetClave)) {
                                                        const firstCell = row.cells[0];
                                                        if (firstCell && !firstCell.querySelector('.ciro-check-badge')) {
                                                            const originalText = firstCell.innerText.trim();
                                                            firstCell.innerHTML = `
                                                                <div class="ciro-check-badge" style="display: flex; flex-direction: column; align-items: center; justify-content: center; background: #ecfdf5; border: 1px solid #10B981; border-radius: 4px; padding: 2px; min-width: 30px; box-shadow: 0 1px 3px rgba(16,185,129,0.2);">
                                                                    <span style="color: #10B981; font-size: 12px; line-height: 1;">✅</span>
                                                                    <span style="color: #059669; font-size: 10px; font-weight: 900; margin-top: 1px;">${originalText}</span>
                                                                </div>`;

                                                            // Auto-scroll robusto para tablas PrimeFaces
                                                            const container = row.closest('.ui-datatable-scrollable-body') || document.scrollingElement;
                                                            if (container) {
                                                                // Usa la posición relativa + math para centrar si es un recuadro
                                                                container.scrollTo({ top: Math.max(0, row.offsetTop - 150), behavior: 'smooth' });
                                                            } else {
                                                                row.scrollIntoView({ behavior: 'smooth', block: 'center' });
                                                            }
                                                        }
                                                        break;
                                                    }
                                                }
                                            };
                                            injectBadge(clave);
                                            setTimeout(() => injectBadge(clave), 500);
                                        }, item.clave);
                                    } catch (e) { }

                                } else {
                                    console.warn(`[SyncService] ⚠️ Respuesta inválida (intento ${attempt + 1}) ${item.clave.substring(0, 10)}: ${check.reason}`);

                                    // --- SISTEMA DE REPOSTAJE (SESIÓN AGOTADA/HTML) ---
                                    // IMPORTANTE: Solo repostar si NO fue un error 500 previo del API.
                                    // Si portalHttp500Count > 0, el HTML viene de un 500 del endpoint de descarga,
                                    // no de una sesión expirada. Recargar el portal no sirve en ese caso.
                                    const isApiError500 = portalHttp500Count > 0;

                                    if ((check.reason.includes('HTML') || check.reason.includes('SESION') || check.reason.includes('Muy pequeño')) && !isApiError500) {
                                        console.log(`[SyncService] ⛽ Repostando sesión... El SRI cortó la conexión. Recargando portal...`);
                                        this.alreadyAutomated = false; // Trigger para que el monitor vuelva a consultar
                                        await this.page.reload({ waitUntil: 'domcontentloaded', timeout: 30000 }).catch(() => { });

                                        // Esperar a que el bot recupere la tabla (máximo 45s)
                                        let recovered = false;
                                        for (let r = 0; r < 45; r++) {
                                            const tableCount = await this.page.locator('[id*="tabla"][id*="_data"] tr[data-ri]').count().catch(() => 0);
                                            if (tableCount > 0) {
                                                recovered = true;
                                                break;
                                            }
                                            await this.page.waitForTimeout(1000);
                                        }

                                        if (recovered) {
                                            console.log('[SyncService] 🚀 Portal recuperado con éxito. Reanudando en el mismo documento...');
                                            attempt--; // No penalizar el intento por falla de sesión
                                            await this.page.waitForTimeout(1000); // Pausa táctica
                                        } else {
                                            console.error('[SyncService] ❌ No se pudo recuperar el portal tras el refresco. El SRI no devolvió la tabla.');
                                            // Usar massiveDownloadError en vez de isStopping para que la UI muestre error real
                                            this.massiveDownloadError = `⚠️ El portal del SRI no respondió al reintento de sesión para ${this.typeName}. Se descargaron ${downloaded} de ${total} documentos. Intente de nuevo más tarde.`;
                                            attempt = maxAttempts;
                                        }
                                    } else if (isApiError500 && (check.reason.includes('HTML') || check.reason.includes('Muy pequeño'))) {
                                        // Error 500 del API de descarga: el portal esta bien pero el endpoint falla.
                                        // No recargar — simplemente contar como fallo y pasar al siguiente documento.
                                        console.warn(`[SyncService] 🔴 Respuesta 500 del API de descarga (HTML/Error page). No es sesión. Fallo duro.`);
                                        attempt = maxAttempts; // Forzar salida del while para este documento
                                    } else if (check.reason.includes('SRI BLOQUEO')) {
                                        console.warn('[SyncService] 🛑 Bloqueo por exceso de peticiones. Pausa larga...');
                                        await new Promise(r => setTimeout(r, 10000));
                                        attempt = maxAttempts;
                                    } else {
                                        const pauseMs = 2000 * (attempt + 1);
                                        console.log(`[SyncService] ⏳ Reintentando en ${pauseMs}ms...`);
                                        await new Promise(r => setTimeout(r, pauseMs));
                                    }
                                }
                            }
                        } catch (e) {
                            console.error(`[SyncService] Error portal intento ${attempt + 1} para ${item.clave}:`, e.message);
                        }
                        attempt++;
                    }

                    if (!success && !this.isStopping) {
                        console.error(`[SyncService] ❌ [PORTAL-AGOTADO] ${item.clave}`);
                        this.globalFailedClaves.push({ clave: item.clave, motivo: `PORTAL: Falló tras ${maxAttempts} reintentos (500/503).`, tipo: this.typeName });
                        // Si el fallo fue por 500/503 sistémico, incrementar contador
                        if (portalHttp500Count > 0) consecutivePortalFailures++;
                        else consecutivePortalFailures = 0; // Resetear si no es un 500/503
                    } else if (success) {
                        consecutivePortalFailures = 0; // Éxito: resetear contador
                    }

                    // Si massiveDownloadError fue establecido (repostaje falló), salir del loop ya
                    if (this.massiveDownloadError) {
                        console.log('[SyncService] 🛑 Saliendo del loop por massiveDownloadError. Cerrando automatización...');
                        this.stopAutomation(); // Detener checkInterval para liberar recursos
                        break;
                    }

                    processed++;
                    if (!success) await new Promise(r => setTimeout(r, 300));
                }
            } else {
                console.log(`[SyncService] 🚀 Periodo Reciente detectado (${this.month}/${this.year}). Usando Turbo Mode (SOAP).`);

                const downloadTask = async (i) => {
                    if (this.isStopping) return;
                    const item = uniqueExtractionData[i];
                    const filePath = path.join(xmlFolder, `${item.clave}.xml`);

                    let skip = false;
                    if (fs.existsSync(filePath)) {
                        try {
                            const stats = fs.statSync(filePath);
                            if (stats.size > 500) skip = true;
                        } catch (e) { }
                    }

                    if (skip) {
                        processed++;
                        downloaded++;
                        this.allDownloadedClaves.add(item.clave);
                        event.sender.send('sync-status', { step: 'PROGRESS', current: processed, total, clave: item.clave, typeName: this.typeName, state: 'EXISTENTE' });
                        return;
                    }

                    let attempt = 0;
                    const maxAttempts = 3;
                    let success = false;

                    while (attempt < maxAttempts && !success && !this.isStopping) {
                        try {
                            if (attempt > 0) {
                                await new Promise(r => setTimeout(r, 2000 * attempt));
                            }

                            event.sender.send('sync-status', {
                                step: 'PROGRESS',
                                current: processed + 1,
                                total,
                                clave: item.clave,
                                typeName: this.typeName,
                                state: attempt > 0 ? `RE-TURBO (${attempt})` : 'DESCARGANDO'
                            });

                            const xmlData = await soap.downloadXml(item.clave);
                            const check = validateXml(xmlData);
                            if (xmlData && check.valid) {
                                const targetPath = path.join(xmlFolder, `${item.clave}.xml`);
                                fs.writeFileSync(targetPath, Buffer.from(xmlData, 'utf8'));
                                downloaded++;
                                this.allDownloadedClaves.add(item.clave);
                                success = true;

                                try {
                                    await this.page.evaluate((clave) => {
                                        const injectBadge = (targetClave) => {
                                            const table = document.getElementById('frmPrincipal:tablaCompRecibidos_data');
                                            if (!table) return;
                                            const rows = table.querySelectorAll('tr');
                                            for (const row of rows) {
                                                if (row.innerText.includes(targetClave)) {
                                                    const firstCell = row.cells[0];
                                                    if (firstCell && !firstCell.querySelector('.ciro-check-badge')) {
                                                        const originalText = firstCell.innerText.trim();
                                                        firstCell.innerHTML = `
                                                            <div class="ciro-check-badge" style="display: flex; flex-direction: column; align-items: center; justify-content: center; background: #ecfdf5; border: 1px solid #10B981; border-radius: 4px; padding: 2px; min-width: 30px; box-shadow: 0 1px 3px rgba(16,185,129,0.2);">
                                                                <span style="color: #10B981; font-size: 12px; line-height: 1;">✅</span>
                                                                <span style="color: #059669; font-size: 10px; font-weight: 900; margin-top: 1px;">${originalText}</span>
                                                            </div>`;

                                                        // Auto-scroll robusto para tablas PrimeFaces
                                                        const container = row.closest('.ui-datatable-scrollable-body') || document.scrollingElement;
                                                        if (container) {
                                                            container.scrollTo({ top: Math.max(0, row.offsetTop - 150), behavior: 'smooth' });
                                                        } else {
                                                            row.scrollIntoView({ behavior: 'smooth', block: 'center' });
                                                        }

                                                    }
                                                    break;
                                                }
                                            }
                                        };
                                        injectBadge(clave);
                                        setTimeout(() => injectBadge(clave), 500);
                                    }, item.clave);
                                } catch (e) { }

                            } else {
                                console.warn(`[SyncService] ⚠️ SOAP intento ${attempt + 1} corrupto para ${item.clave}: ${check.reason}`);
                            }
                        } catch (e) {
                            console.error(`[SyncService] Fallo SOAP intento ${attempt + 1} en clave ${item.clave}:`, e.message);
                            if (e.code === 'SRI_MAINTENANCE' || e.message.includes('MANTENIMIENTO')) {
                                console.log('[SyncService] 🛑 Deteniendo por mantenimiento SRI.');
                                this.isStopping = true;
                                event.sender.send('sync-status', {
                                    step: 'ERROR',
                                    message: '⚠️ EL SERVICO DE DESCARGA (SOAP) DEL SRI ESTÁ EN MANTENIMIENTO.',
                                    typeName: this.typeName
                                });
                                attempt = maxAttempts;
                            }
                        }
                        attempt++;
                    }

                    if (!success && !this.isStopping) {
                        console.warn(`[SyncService] 🔄 [FALLBACK] Turbo falló para ${item.clave}. Intentando vía Portal...`);

                        // Si falla Turbo, intentamos una vez más vía Portal (usando el método robusto que ya arreglamos)
                        try {
                            const result = await this.page.evaluate(async (args) => {
                                const { btnId, fetchUrl } = args;
                                const viewStateEl = document.querySelector('input[name="javax.faces.ViewState"]');
                                if (!viewStateEl) return { error: 'NO_VIEWSTATE' };
                                const params = new URLSearchParams();
                                params.append('frmPrincipal', 'frmPrincipal');
                                params.append('javax.faces.ViewState', viewStateEl.value);
                                params.append(btnId, btnId);
                                const response = await fetch(fetchUrl, {
                                    method: 'POST',
                                    headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'Referer': fetchUrl },
                                    body: params.toString(),
                                    credentials: 'same-origin'
                                });
                                if (!response.ok) return { error: `HTTP_${response.status}` };
                                const arrayBuffer = await response.arrayBuffer();
                                const bytes = Array.from(new Uint8Array(arrayBuffer));
                                // Actualizar ViewState para el siguiente (si lo hay)
                                const responseText = new TextDecoder().decode(new Uint8Array(bytes));
                                const vsMatch = responseText.match(/id="javax\.faces\.ViewState"><\!\[CDATA\[(.*?)\]\]>/);
                                if (vsMatch && vsMatch[1]) {
                                    document.querySelectorAll('input[name="javax.faces.ViewState"]').forEach(el => el.value = vsMatch[1]);
                                }
                                return { bytes };
                            }, { btnId: item.id, fetchUrl: currentUrl });

                            if (result && result.bytes) {
                                const fbBuffer = Buffer.from(result.bytes);
                                const check = validateXml(fbBuffer);
                                if (check.valid) {
                                    fs.writeFileSync(filePath, fbBuffer);
                                    downloaded++;
                                    this.allDownloadedClaves.add(item.clave);
                                    success = true;
                                    console.log(`[SyncService] ✅ Fallback Portal OK: ${item.clave.substring(0, 10)}...`);

                                    try {
                                        await this.page.evaluate((clave) => {
                                            const injectBadge = (targetClave) => {
                                                const table = document.getElementById('frmPrincipal:tablaCompRecibidos_data');
                                                if (!table) return;
                                                const rows = table.querySelectorAll('tr');
                                                for (const row of rows) {
                                                    if (row.innerText.includes(targetClave)) {
                                                        const firstCell = row.cells[0];
                                                        if (firstCell && !firstCell.querySelector('.ciro-check-badge')) {
                                                            const originalText = firstCell.innerText.trim();
                                                            firstCell.innerHTML = `
                                                                <div class="ciro-check-badge" style="display: flex; flex-direction: column; align-items: center; justify-content: center; background: #ecfdf5; border: 1px solid #10B981; border-radius: 4px; padding: 2px; min-width: 30px; box-shadow: 0 1px 3px rgba(16,185,129,0.2);">
                                                                    <span style="color: #10B981; font-size: 12px; line-height: 1;">✅</span>
                                                                    <span style="color: #059669; font-size: 10px; font-weight: 900; margin-top: 1px;">${originalText}</span>
                                                                </div>`;

                                                            // Auto-scroll robusto para tablas PrimeFaces
                                                            const container = row.closest('.ui-datatable-scrollable-body') || document.scrollingElement;
                                                            if (container) {
                                                                container.scrollTo({ top: Math.max(0, row.offsetTop - 150), behavior: 'smooth' });
                                                            } else {
                                                                row.scrollIntoView({ behavior: 'smooth', block: 'center' });
                                                            }

                                                        }
                                                        break;
                                                    }
                                                }
                                            };
                                            injectBadge(clave);
                                            setTimeout(() => injectBadge(clave), 500);
                                        }, item.clave);
                                    } catch (e) { }

                                }
                            }
                        } catch (portalErr) {
                            console.error(`[SyncService] Fallback Portal también falló para ${item.clave}:`, portalErr.message);
                        }

                        if (!success) {
                            this.globalFailedClaves.push({ clave: item.clave, motivo: 'TURBO/PORTAL AGOTADOS TRAS REINTENTOS', tipo: this.typeName });
                        }
                    }
                    processed++;
                };

                for (let i = 0; i < uniqueExtractionData.length; i += concurrency) {
                    if (this.isStopping) break;
                    const batch = uniqueExtractionData.slice(i, i + concurrency).map((_, idx) => downloadTask(i + idx));
                    await Promise.all(batch);
                }
            } // Fin isOldPeriod Else Block
        } // Fin de Recibidos Else Block

        return await this.handlePhaseCompletion(downloaded, skipped, total, event, downloadBaseDir);

        } catch (error) {
            this.isSyncing = false;
            if (this.browser) await this.browser.close().catch(() => { });
            console.error('[SyncService] Error Nuclear:', error);
            return { success: false, error: this.translateError(error) };
        } finally {
            this.isSyncing = false;
        }
    }

    /**
     * Maneja la finalización de una fase de sincronización (un tipo de documento)
     * y decide si continuar con el siguiente o cerrar el proceso.
     */
    async handlePhaseCompletion(downloaded, skipped, total, event, downloadBaseDir) {
        this.totalDownloadedCount += downloaded;
        this.totalSkippedCount += skipped;
        this.totalFoundCount += total;

        // --- LÓGICA DE ITERACIÓN DIARIA (EMITIDOS) ---
        if (this.mode === 'EMITIDOS' && this.isDailyMode) {
            let lastDay = new Date(this.year, this.month, 0).getDate();
            
            // Protección: El SRI no permite consultar Emitidos del "día de hoy", sólo hasta "ayer"
            const today = new Date();
            const sameYear = Number(this.year || 0) === today.getFullYear();
            const sameMonth = Number(this.month || 0) === (today.getMonth() + 1);

            if (sameYear && sameMonth) {
                lastDay = Math.min(lastDay, today.getDate() - 1);
            }

            if (this.currentSearchDay < lastDay && !this.isStopping && !this.massiveDownloadError) {
                this.currentSearchDay++;
                console.log(`[SyncService] ➡️ Fase diaria completada. Avanzando al día ${this.currentSearchDay} de ${lastDay}...`);
                this.alreadyAutomated = false;
                event.sender.send('sync-status', { step: 'CONNECTING', typeName: this.typeName, message: `Consultando: Día ${this.currentSearchDay} de ${lastDay}...` });
                
                // Bug 1 fix: Recargar página para resetear el estado JSF del servidor.
                // Después de la extracción AJAX de detalles, el component tree de JSF queda
                // en estado "detalle" y las consultas siguientes devuelven "no existen datos".
                if (this.page && !this.page.isClosed() && (downloaded > 0 || total > 0)) {
                    console.log(`[SyncService] 🔄 Recargando portal para resetear estado JSF (${downloaded} docs procesados en día ${this.currentSearchDay - 1})...`);
                    try {
                        await this.page.reload({ waitUntil: 'domcontentloaded', timeout: 30000 });
                        // Esperar a que el formulario de búsqueda esté disponible tras la recarga
                        await this.page.waitForSelector('input[id*="calendarFechaDesde_input"], input[id*="FechaEmision"], select[id*="frmPrincipal:cmbTipoComprobante"]', { timeout: 15000 }).catch(() => {});
                        await this.page.waitForTimeout(500);
                    } catch (reloadErr) {
                        console.warn(`[SyncService] ⚠️ Recarga de portal falló: ${reloadErr.message}. Continuando...`);
                    }
                }
                
                // Retornar control para que el intervalo central siga el ciclo
                return { success: true, morePending: true, nextType: this.typeName, continueDay: true, downloaded, skipped, total, path: downloadBaseDir };
            } else {
                this.currentSearchDay = 1; // Reiniciar para el siguiente tipo si aplica
            }
        }

        // --- LÓGICA DE CONTINUACIÓN MULTI-TIPO ---
        const hasMore = this.currentTypeIdx < this.typesQueue.length - 1;
        console.log(`[SyncService] 🏁 Fase ${this.typeName} Finalizada (${this.currentTypeIdx + 1}/${this.typesQueue.length}). ¿Hay más?: ${hasMore}`);

        if (this.massiveDownloadError) {
            const errMsg = this.massiveDownloadError;
            this.massiveDownloadError = null; // Reset
            console.log('[SyncService] 🛑 Fase abortada. Cerrando automatización y navegador...');
            this.stopAutomation(); // Detener checkInterval
            this.isSyncing = false;
            if (this.browser) { await this.browser.close().catch(() => { }); this.browser = null; this.page = null; }
            return { success: false, error: errMsg, downloaded, skipped, total, path: downloadBaseDir };
        }

        if (this.isStopping) {
            console.log('[SyncService] 🛑 Sincronización interrumpida. No se continuará con el siguiente tipo.');
            return { success: true, downloaded, skipped, total, path: downloadBaseDir, morePending: false };
        }

        if (hasMore) {
            this.currentTypeIdx++;
            this.updateTypeName();
            this.alreadyAutomated = false; // Reset para permitir que el loop SRIPage aplique el nuevo filtro
            this.sriHasNoData = false; // Reset de flag de vacío para el nuevo tipo
            this.isSyncing = false;

            console.log(`[SyncService] ✅ Fase completada. Saltando al siguiente tipo: ${this.typeName} (${this.currentTypeIdx + 1}/${this.typesQueue.length})`);

            event.sender.send('sync-status', {
                step: 'CONNECTING',
                typeName: this.typeName,
                message: `Tipo completado. Cambiando a ${this.typeName}...`
            });

            return {
                success: true,
                downloaded,
                skipped,
                total,
                path: downloadBaseDir,
                morePending: true,
                nextType: this.typeName
            };
        }

        // Si es el último o único, cerramos
        if (this.browser) {
            await this.browser.close().catch(() => { });
            this.browser = null;
            this.page = null;
        }

        this.isSyncing = false;

        // Si al final de todo no se encontró absolutamente nada en ningún tipo
        if (this.totalFoundCount === 0) {
            return {
                success: true,
                downloaded: 0,
                skipped: 0,
                total: 0,
                path: downloadBaseDir,
                morePending: false,
                isEmpty: true // Flag especial para el renderer
            };
        }

        const durationMs = Date.now() - this.syncStartTime;
        const durationStr = (durationMs / 1000).toFixed(1) + 's';

        console.log(`[SyncService] 🏁 Sincronización Total Finalizada en ${durationStr}. Docs: ${this.totalFoundCount}`);

        return {
            success: true,
            downloaded: this.totalDownloadedCount,
            skipped: this.totalSkippedCount,
            total: this.totalFoundCount,
            path: downloadBaseDir,
            morePending: false,
            duration: durationStr,
            downloadedClaves: Array.from(this.allDownloadedClaves),
            failedClaves: this.globalFailedClaves // BCR: Retornar la lista negra de fallos
        };
    }
}

module.exports = SyncService;
