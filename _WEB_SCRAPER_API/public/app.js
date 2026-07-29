/**
 * Ayudante para obtener la fecha exacta de Ecuador (GMT-5)
 * Sarah 104 Standard: Evita discrepancias por zona horaria de la PC
 */
function getEcuadorDate() {
    const d = new Date();
    const utc = d.getTime() + (d.getTimezoneOffset() * 60000);
    return new Date(utc + (3600000 * -5));
}

/**
 * SHOW PREMIUM TOAST
 * Notificación elegante que no interrumpe el flujo ni cierra Swals.
 * Sarah 104 Standard: UX Premium sin bloqueos de librería.
 */
window.showPremiumToast = (title, message, icon = 'verified', color = 'emerald') => {
    let container = document.getElementById('premium-toast-container');
    if (!container) {
        container = document.createElement('div');
        container.id = 'premium-toast-container';
        container.className = 'fixed top-8 right-8 z-[999999] flex flex-col gap-4 pointer-events-none';
        document.body.appendChild(container);
    }

    const toast = document.createElement('div');
    const colorClass = color === 'emerald' ? 'bg-[#10b981]' : 'bg-[#6366f1]';

    toast.className = `${colorClass} text-white px-6 py-4 rounded-2xl shadow-[0_20px_50px_rgba(0,0,0,0.3)] flex items-center gap-4 transform translate-x-full opacity-0 transition-all duration-500 border border-white/20 backdrop-blur-xl pointer-events-auto`;
    toast.style.minWidth = '300px';

    toast.innerHTML = `
        <div class="w-10 h-10 bg-white/20 rounded-xl flex items-center justify-center border border-white/30 shadow-inner">
            <span class="material-symbols-outlined text-xl">${icon}</span>
        </div>
        <div class="flex flex-col">
            <p class="text-[10px] font-black uppercase tracking-[0.2em] m-0 leading-tight">${title.substring(0, 25)}${title.length > 25 ? '...' : ''}</p>
            <p class="text-[11px] font-bold text-white/90 m-0 mt-0.5">${message}</p>
        </div>
    `;

    container.appendChild(toast);

    // Animación de entrada
    requestAnimationFrame(() => {
        setTimeout(() => {
            toast.classList.remove('translate-x-full', 'opacity-0');
            toast.classList.add('translate-x-0', 'opacity-100');
        }, 10);
    });

    // Auto-destrucción con salida suave
    setTimeout(() => {
        toast.classList.add('translate-x-full', 'opacity-0');
        setTimeout(() => toast.remove(), 600);
    }, 3500);
};

// --- GLOBAL STYLES INJECTION (SaaS Pro) ---
(function injectGlobalStyles() {
    const style = document.createElement('style');
    style.textContent = `
        .scroll-slim::-webkit-scrollbar { width: 6px; height: 6px; }
        .scroll-slim::-webkit-scrollbar-track { background: transparent; }
        .scroll-slim::-webkit-scrollbar-thumb { background: #cbd5e1; border-radius: 10px; }
        .scroll-slim::-webkit-scrollbar-thumb:hover { background: #94a3b8; }
        
        #gpDetailsOverlay {
            backdrop-filter: blur(20px);
            background: rgba(255, 255, 255, 0.95);
        }
    `;
    document.head.appendChild(style);
})();

let selectedFiles = null;
let lastAnalysisStats = null; // Guardar estadísticas del análisis inicial para el reporte final
let currentLicenseTier = 1; // 1: Standard, 2: Premium (Sarah 104 Tiering)
let isProcessing = false; // Flag para bloquear la UI durante procesos largos (Sarah 104 Standard)
localStorage.removeItem('sri_pass_tmp'); // Seguridad Sarah 104: No persistir credenciales SRI

const rucInput = document.getElementById('ruc');
const selectFileBtn = document.getElementById('selectFileBtn');
const selectXmlFolderBtn = document.getElementById('selectXmlFolderBtn');

const processBtn = document.getElementById('processBtn');
const fileInfo = document.getElementById('fileInfo');
const fileName = document.getElementById('fileName');
const clavesCount = document.getElementById('clavesCount');
const progress = document.getElementById('progress');
const progressText = document.getElementById('progressText');
const result = document.getElementById('result');
const resultsTable = document.getElementById('resultsTable');
const initialProcessView = document.getElementById('initialProcessView');
const openFolderBtn = document.getElementById('openFolderBtn');
const clearCredsBtn = document.getElementById('clearCredsBtn');

const renameXmlsBtn = document.getElementById('renameXmlsBtn');
const compareTxtBtn = document.getElementById('compareTxtBtn');
const removeDuplicatesBtn = document.getElementById('removeDuplicatesBtn');
const checkAnnulledBtn = document.getElementById('checkAnnulledBtn');
// const printPdfsBtn = document.getElementById('printPdfsBtn');
const btnAts = document.getElementById('btnAts');
const atsLockIcon = document.getElementById('atsLockIcon');
const smartSyncBtn = document.getElementById('smartSyncBtn');
const btn104 = document.getElementById('btn104');
const btnSemestral = document.getElementById('btnSemestral');
const renamePdfsBtn = document.getElementById('renamePdfsBtn');
const lookupRucBtn = document.getElementById('lookupRucBtn');
const viewDocsBtn = document.getElementById('viewDocsBtn');
const btnGp = document.getElementById('btnGp');


const taxpayerDisplay = document.getElementById('taxpayerDisplay');
const taxpayerName = document.getElementById('taxpayerName');
const generateMissingRidesBtn = document.getElementById('generateMissingRidesBtn');

// Modal Sincronizador SRI (Light Mode)
const syncModal = document.getElementById('syncModal');
const syncYear = document.getElementById('syncYear');
const syncMonth = document.getElementById('syncMonth');
const syncType = document.getElementById('syncType');
const syncRuc = document.getElementById('syncRuc');
const syncPass = document.getElementById('syncPass');
const toggleSyncPass = document.getElementById('toggleSyncPass');
const btnSyncRecibidos = document.getElementById('btnSyncRecibidos');
const btnSyncEmitidos = document.getElementById('btnSyncEmitidos');
const closeSyncModalBtn = document.getElementById('closeSyncModalBtn');

// TIMER Dinámico (Sarah 104)
const timerContainer = document.getElementById('timerContainer');
const processingTimer = document.getElementById('processingTimer');
const pdfToggle = document.getElementById('pdfToggle');
const pdfToggleContainer = document.getElementById('pdfToggleContainer');
const syncPdfToggle = document.getElementById('syncPdfToggle');
let timerInterval = null;

// Sincronizar los dos toggles de PDF
if (pdfToggle && syncPdfToggle) {
    pdfToggle.addEventListener('change', () => { syncPdfToggle.checked = pdfToggle.checked; });
    syncPdfToggle.addEventListener('change', () => { pdfToggle.checked = syncPdfToggle.checked; });
}
let timerStart = 0;

function startTimer() {
    if (timerInterval) clearInterval(timerInterval);
    timerStart = Date.now();
    if (timerContainer) timerContainer.classList.remove('hidden');
    timerInterval = setInterval(() => {
        const elapsed = Date.now() - timerStart;
        const minutes = Math.floor(elapsed / 60000);
        const seconds = Math.floor((elapsed % 60000) / 1000);
        const decimas = Math.floor((elapsed % 1000) / 100);

        const minStr = String(minutes).padStart(2, '0');
        const secStr = String(seconds).padStart(2, '0');
        const timeText = `${minStr}:${secStr}.${decimas}`;

        // Actualizar cronómetro principal (SaaS Dashboard)
        if (processingTimer) processingTimer.textContent = timeText;

        // Actualizar cronómetro en alertas flotantes (Sarah 104 Swal)
        const swalTimer = document.getElementById('swal-timer');
        if (swalTimer) swalTimer.textContent = `${minStr}:${secStr}`;
    }, 100);
}

function stopTimer() {
    if (timerInterval) {
        clearInterval(timerInterval);
        timerInterval = null;
    }
    if (timerContainer) timerContainer.classList.add('hidden');
}



/**
 * Dinamiza el rango de años fiscales (Últimos 5 años)
 * Sarah 104 - Core Alignment
 */
function populateYears() {
    if (!syncYear) return;
    const currentYear = getEcuadorDate().getFullYear();
    syncYear.innerHTML = '';

    // Generar 5 años (Año actual + 4 previos)
    for (let i = 0; i < 5; i++) {
        const year = currentYear - i;
        const opt = document.createElement('option');
        opt.value = String(year);
        opt.textContent = String(year);
        if (i === 0) opt.selected = true; // El año actual por defecto
        syncYear.appendChild(opt);
    }
}

/**
 * Limpia los mensajes de error eliminando el boilerplate de Electron IPC
 * @param {string} msg 
 */
/**
 * Muestra una alerta premium cuando el RUC de los documentos no coincide con el de la app
 */
function showRucMismatchAlert(expectedRuc, foundRuc, isFolder = true) {
    const mainMsg = isFolder ? 'La carpeta seleccionada' : 'La información seleccionada';
    const subtitle = isFolder ? 'Discrepancia detectada en el origen de datos' : 'Discrepancia detectada en los archivos';

    return Swal.fire({
        padding: '0',
        background: '#fff',
        width: '500px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                <div style="width: 80px; height: 80px; background: #FEF2F2; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #FEE2E2; color: #EF4444;">
                    <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">link_off</span>
                </div>
                <h2 style="font-size: 1.6rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; letter-spacing: -0.01em; text-transform: uppercase;">¡RUC INCORRECTO!</h2>
                <p style="font-size: 0.9rem; color: #94A3B8; margin-bottom: 25px; font-weight: 600; text-transform: uppercase; tracking: 0.05em;">${subtitle}</p>
                
                <div style="background: #F8FAFC; border: 1px solid #F1F5F9; padding: 25px; border-radius: 20px; width: 90%; margin-bottom: 20px; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.02);">
                    <p style="margin-bottom: 15px; font-weight: 700; font-size: 0.9rem; color: #475569; text-align: center; text-transform: uppercase;">${mainMsg} no pertenece a esta cuenta.</p>
                    <div style="display: grid; gap: 10px;">
                        <div style="background: white; padding: 12px 16px; border-radius: 12px; border: 1px solid #9055FD; display: flex; items-center; justify-content: space-between;">
                            <span style="font-size: 0.7rem; color: #9055FD; font-weight: 800; text-transform: uppercase;">RUC CIROTAX:</span>
                            <b style="color: #1e293b; font-size: 1rem; font-family: 'Inter', monospace;">${expectedRuc}</b>
                        </div>
                        <div style="background: white; padding: 12px 16px; border-radius: 12px; border: 1px solid #EF4444; display: flex; items-center; justify-content: space-between;">
                             <span style="font-size: 0.7rem; color: #EF4444; font-weight: 800; text-transform: uppercase;">RUC ARCHIVOS:</span>
                            <b style="color: #1e293b; font-size: 1rem; font-family: 'Inter', monospace;">${foundRuc || 'DESCONOCIDO'}</b>
                        </div>
                    </div>
                </div>
                <p style="font-size: 0.85rem; color: #64748B; padding: 0 30px; line-height: 1.6; text-align: center; font-weight: 500;">
                    Por favor verifica que hayas seleccionado los archivos correctos del cliente.
                </p>
            </div>
        `,
        confirmButtonText: 'ENTENDIDO',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-primary w-[90%] mb-10'
        }
    });
}

/**
 * Detecta si el error es una discrepancia de RUC y muestra la alerta premium correspondiente (Sarah 104)
 */
function checkAndHandleRucMismatch(errorMsg) {
    if (typeof errorMsg === 'string' && errorMsg.startsWith('RUC_MISMATCH|')) {
        const parts = errorMsg.split('|');
        const expected = parts[1];
        const found = parts[2];
        const type = parts[3]; // 'folder' o 'content'
        showRucMismatchAlert(expected, found, type === 'folder');
        return true;
    }
    return false;
}

/**
 * Muestra una alerta de ERROR con diseño SaaS Premium (White Card)
 */
function showErrorAlert(title, text, subtitle = '') {
    return Swal.fire({
        padding: '0',
        background: '#fff',
        width: '450px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                <div style="width: 72px; height: 72px; background: #FEF2F2; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #FEE2E2; color: #EF4444;">
                    <span class="material-symbols-outlined" style="font-size: 36px; font-weight: bold;">error</span>
                </div>
                <h2 style="font-size: 1.4rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; text-transform: uppercase; letter-spacing: -0.01em;">${title}</h2>
                ${subtitle ? `<p style="font-size: 0.85rem; color: #94A3B8; margin-bottom: 20px; font-weight: 600; text-transform: uppercase;">${subtitle}</p>` : ''}
                
                <div style="background: #FFF5F5; border: 1px solid #FED7D7; padding: 20px; border-radius: 16px; width: 90%; text-align: center; margin-bottom: 10px;">
                    <p style="font-size: 0.95rem; color: #C53030; margin: 0; font-weight: 500; line-height: 1.5;">${text}</p>
                </div>
            </div>
        `,
        confirmButtonText: 'ENTENDIDO',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-danger-outline w-[90%] mb-10'
        }
    });
}

/**
 * Muestra la alerta de periodo no permitido con diseño premium (Sarah 104)
 * Replicado del diseño de Buscar Anulados (Imagen 1)
 */
function showPeriodNotAllowedAlert(dominantMonth, isTxt = false) {
    const mainMsg = isTxt ? 'El archivo TXT contiene documentos de meses anteriores.' : 'La carpeta contiene documentos de meses anteriores.';
    return Swal.fire({
        padding: '0',
        background: '#fff',
        width: '500px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                <div style="width: 80px; height: 80px; background: #FFF1F2; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #FFE4E6; color: #E11D48;">
                    <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">error</span>
                </div>
                <h2 style="font-size: 1.6rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; letter-spacing: -0.01em; text-transform: uppercase;">PERIODO NO PERMITIDO</h2>
                
                <div style="background: #FFF1F2; border: 1px solid #FFE4E6; padding: 25px; border-radius: 20px; width: 90%; margin-bottom: 20px; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.02); text-align: center;">
                    <p style="margin-bottom: 15px; font-weight: 600; font-size: 0.95rem; color: #E11D48; line-height: 1.5;">${mainMsg}</p>
                    <div style="background: white; padding: 15px; border-radius: 12px; border: 1px solid #FFE4E6;">
                        <p style="font-size: 0.85rem; color: #E11D48; font-weight: 800; margin: 0; text-transform: uppercase;">MES DETECTADO: ${dominantMonth}</p>
                    </div>
                </div>
                <p style="font-size: 0.85rem; color: #E11D48; padding: 0 35px; line-height: 1.6; text-align: center; font-weight: 600;">
                    Tras el día 7 del mes actual, el SRI solo permite consultas masivas del mes en curso.
                </p>
            </div>
        `,
        confirmButtonText: 'ENTENDIDO',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-danger-outline w-[90%] mb-10'
        }
    });
}

/**
 * Muestra una alerta de MANTENIMIENTO con diseño SaaS Premium (White Card)
 */
function showMaintenanceAlert(text) {
    return Swal.fire({
        padding: '0',
        background: '#fff',
        width: '480px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #1e293b; padding: 40px 30px 20px 30px; font-family: 'Inter', sans-serif;">
                <div style="width: 85px; height: 85px; background: #FFF7ED; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 25px; border: 5px solid #FFEDD5; color: #F59E0B; box-shadow: 0 10px 15px -3px rgba(245, 158, 11, 0.1);">
                    <span class="material-symbols-outlined" style="font-size: 44px; font-weight: 800;">engineering</span>
                </div>
                
                <h2 style="font-size: 1.6rem; font-weight: 900; color: #1e293b; margin: 0 0 5px 0; letter-spacing: -0.025em; text-transform: uppercase;">SRI EN MANTENIMIENTO</h2>
                <p style="font-size: 0.85rem; color: #94A3B8; margin-bottom: 30px; font-weight: 800; text-transform: uppercase; letter-spacing: 0.05em;">Servicio Temporalmente No Disponible</p>
                
                <div style="background: #FFFBEB; border: 1px solid #FEF3C7; padding: 25px; border-radius: 20px; width: 100%; text-align: center; margin-bottom: 25px; display: flex; flex-direction: column; align-items: center; gap: 12px; box-shadow: inset 0 2px 4px rgba(251, 191, 36, 0.05);">
                    <div style="display: flex; align-items: center; gap: 10px; color: #D97706; font-weight: 900; font-size: 0.9rem;">
                        <span class="material-symbols-outlined" style="font-size: 24px;">warning</span>
                        <span style="letter-spacing: -0.01em;">${text.toUpperCase()}</span>
                    </div>
                </div>
                
                <p style="font-size: 0.85rem; color: #64748B; padding: 0 10px; text-align: center; line-height: 1.6; font-weight: 500; margin-bottom: 20px;">
                    La plataforma oficial del SRI está bajo mantenimiento programado o presenta intermitencias masivas.
                </p>
            </div>
        `,
        confirmButtonText: 'ENTENDIDO',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-primary w-[90%] mb-12 h-14 rounded-2xl text-sm font-black shadow-lg shadow-primary/30 hover:scale-[1.02] transition-all'
        }
    });
}

/**
 * Muestra una alerta de ADVERTENCIA con diseño SaaS Premium (White Card)
 */
function showWarningAlert(title, text, confirmText = 'CONTINUAR', subtitle = '', showCancel = true) {
    return Swal.fire({
        padding: '0',
        background: '#fff',
        width: '450px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 25px; padding-bottom: 15px;">
                <div style="font-size: 3rem; margin-bottom: 15px; color: #f59e0b;">
                    <svg xmlns="http://www.w3.org/2000/svg" width="56" height="56" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"></path><line x1="12" y1="9" x2="12" y2="13"></line><line x1="12" y1="17" x2="12.01" y2="17"></line></svg>
                </div>
                <h2 style="font-size: 1.4rem; font-weight: 700; color: #1e293b; margin: 0 0 5px 0;">${title}</h2>
                ${subtitle ? `<p style="font-size: 0.9rem; color: #64748b; margin-bottom: 15px;">${subtitle}</p>` : ''}
                
                <div style="background: #fffbeb; border: 1px solid #fef3c7; padding: 15px; border-radius: 12px; width: 90%; text-align: center; margin-bottom: 5px;">
                    <p style="font-size: 0.95rem; color: #92400e; margin: 0;">${text}</p>
                </div>
            </div>
        `,
        showCancelButton: !!showCancel,
        showConfirmButton: true,
        buttonsStyling: false,
        confirmButtonText: confirmText,
        cancelButtonText: 'CANCELAR',
        customClass: {
            actions: 'swal2-actions-row',
            confirmButton: 'premium-btn-primary',
            ...(showCancel ? { cancelButton: 'premium-btn-danger-outline' } : {})
        }
    });
}

function cleanErrorMsg(msg) {
    if (!msg) return '';
    return msg
        .replace(/^Error invoking remote method '.*?':\s*/, '')
        .replace(/^Error:\s*/, '')
        .replace(/[🛑ℹ️⚠️]\s*ERROR DE SEGURIDAD\s*[🛑ℹ️⚠️]?/gi, '') // Limpieza global de prefijos de seguridad
        .replace(/^\s+/, '') // Quitar saltos de línea iniciales
        .trim();
}

let processingMode = 'txt'; // 'txt' o 'xml'

/**
 * Valida si el RUC ingresado es válido (13 dígitos que terminen en 001)
 */
function isRucValid() {
    const val = rucInput.value.trim();
    return val.length === 13 && val.endsWith('001');
}

/**
 * Consulta y muestra el nombre del contribuyente vinculado al RUC actual
 * Sarah 104 - CX Strategy
 */
async function updateTaxpayerName() {
    if (!taxpayerDisplay || !taxpayerName) return;

    const ruc = rucInput.value.trim();
    if (ruc.length !== 13 || !ruc.endsWith('001')) {
        taxpayerDisplay.classList.add('hidden');
        return;
    }

    try {
        taxpayerDisplay.classList.remove('hidden');
        taxpayerName.textContent = 'Buscando...';

        // Usar el servicio de detalle que ya existe en el core
        const result = await window.electronAPI.lookupRucDetail(ruc);

        if (result && result.success && result.razonSocial) {
            taxpayerName.textContent = result.razonSocial;
        } else {
            taxpayerName.textContent = 'NOMBRE NO DISPONIBLE';
        }
    } catch (error) {
        console.error('[Taxpayer] Error:', error);
        taxpayerName.textContent = 'ERROR AL CONSULTAR';
    }
}

/**
 * Actualiza el estado de los botones de la interfaz según la validez del RUC
 */
function updateInterfaceState() {
    const valid = isRucValid();
    const rucValue = rucInput.value.trim();

    // El botón de borrar se activa solo si hay texto escrito
    if (clearCredsBtn) {
        clearCredsBtn.disabled = (rucValue.length === 0) || isProcessing;
    }

    // Paso 2: Origen de datos
    selectFileBtn.disabled = !valid || isProcessing;
    selectXmlFolderBtn.disabled = !valid || isProcessing;


    // Caja de Herramientas
    renameXmlsBtn.disabled = !valid || isProcessing;
    compareTxtBtn.disabled = !valid || isProcessing;
    removeDuplicatesBtn.disabled = !valid || isProcessing;
    checkAnnulledBtn.disabled = !valid || isProcessing;
    if (btn104) btn104.disabled = !valid || isProcessing;
    if (btnAts) {
        // Habilitar si el RUC es válido para permitir mostrar mensaje comercial si no es Premium
        btnAts.disabled = !valid || isProcessing;
    }
    if (btnSemestral) btnSemestral.disabled = !valid || isProcessing;
    if (renamePdfsBtn) renamePdfsBtn.disabled = !valid || isProcessing;
    if (lookupRucBtn) lookupRucBtn.disabled = isProcessing;
    if (viewDocsBtn) viewDocsBtn.disabled = !valid || isProcessing;
    if (btnGp) btnGp.disabled = !valid || isProcessing;
    if (generateMissingRidesBtn) generateMissingRidesBtn.disabled = !valid || isProcessing;

    // Paso 3: Procesar (Depende de RUC Y de archivos seleccionados)
    if (pdfToggle) pdfToggle.disabled = !valid || isProcessing;
    if (pdfToggleContainer) {
        if (!valid || isProcessing) {
            pdfToggleContainer.style.opacity = '0.3';
            pdfToggleContainer.style.pointerEvents = 'none';
        } else {
            pdfToggleContainer.style.opacity = '1';
            pdfToggleContainer.style.pointerEvents = 'auto';
        }
    }

    if (!valid || isProcessing) {
        processBtn.disabled = true;
        smartSyncBtn.disabled = true;
        if (processBtn.innerText !== 'PROCESAR' && !isProcessing) {
            processBtn.innerText = 'PROCESAR';
        }
    } else {
        const hasSelection = (selectedFiles !== null && selectedFiles.length > 0);
        let totalNews = 0;
        if (lastAnalysisStats) {
            for (const s of Object.values(lastAnalysisStats)) totalNews += (s.new || 0);
        }

        // Si hay archivos pero ninguno es nuevo -> Permitir Reprocesar (Sarah 104)
        if (hasSelection && totalNews === 0 && !isProcessing) {
            processBtn.disabled = false;
            processBtn.innerText = 'RE-PROCESAR TODO';
            processBtn.classList.add('btn-up-to-date');
            processBtn.style.opacity = '1';
        } else {
            processBtn.disabled = !hasSelection || isProcessing;
            processBtn.classList.remove('btn-up-to-date');
            if ((processBtn.innerText === 'TODO AL DÍA' || processBtn.innerText === 'RE-PROCESAR TODO') && totalNews > 0) {
                processBtn.innerText = 'PROCESAR';
                processBtn.style.opacity = '1';
            }
        }

        smartSyncBtn.disabled = false;
        // Solo resetear texto si no está en un estado especial
        if (processBtn.innerText !== 'PROCESAR' && processBtn.innerText !== 'COMPLETADO' && processBtn.innerText !== 'TODO AL DÍA' && processBtn.innerText !== 'RE-PROCESAR TODO') {
            processBtn.innerText = 'PROCESAR';
            processBtn.style.opacity = '1';
        }
    }
    // Tooltips o indicadores visuales (High-Tech V2)
    const rucStatus = document.getElementById('rucStatus');
    if (rucStatus) {
        const dot = rucStatus.querySelector('div');
        const text = rucStatus.querySelector('span');
        const val = rucInput.value.trim();
        const len = val.length;

        if (valid) {
            text.textContent = "✔ RUC VINCULADO Y VÁLIDO";
            text.className = "text-[10px] font-black text-success uppercase tracking-widest";
            dot.className = "w-2.5 h-2.5 rounded-full bg-success shadow-[0_0_8px_rgba(0,186,83,0.5)]";
        } else {
            text.className = "text-[10px] font-black text-slate-400 uppercase tracking-widest";
            dot.className = "w-2.5 h-2.5 rounded-full bg-slate-200";

            if (len === 0) {
                text.textContent = "ESPERANDO RUC...";
            } else if (len < 13) {
                text.textContent = `RUC INCOMPLETO (${len}/13)`;
                text.classList.replace('text-slate-400', 'text-amber-500');
                dot.classList.replace('bg-slate-200', 'bg-amber-400');
            } else if (len === 13 && !val.endsWith('001')) {
                text.textContent = "DEBE TERMINAR EN 001";
                text.classList.replace('text-slate-400', 'text-rose-500');
                dot.classList.replace('bg-slate-200', 'bg-rose-500');
            } else if (len > 13) {
                text.textContent = "DEMASIADO LARGO";
                text.classList.replace('text-slate-400', 'text-rose-600');
                dot.classList.replace('bg-slate-200', 'bg-rose-600');
            } else {
                text.textContent = "INVÁLIDO";
            }
        }
    }
}

/**
 * Muestra una alerta de ÉXITO con diseño SaaS Premium (White Card)
 */
function showSuccessAlert(title, text, subtitle = '') {
    return Swal.fire({
        padding: '0',
        background: '#ffffff',
        color: '#1e293b',
        width: '480px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                <div style="width: 80px; height: 80px; background: #ECFDF5; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #D1FAE5; color: #10B981;">
                    <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">verified</span>
                </div>
                <h2 style="font-size: 1.6rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; letter-spacing: -0.01em; text-transform: uppercase;">${title}</h2>
                ${subtitle ? `<p style="font-size: 0.9rem; color: #94A3B8; margin-bottom: 20px; font-weight: 600; text-transform: uppercase;">${subtitle}</p>` : ''}
                
                <div style="background: #F0FDF4; border: 1px solid #DCFCE7; padding: 25px; border-radius: 20px; width: 90%; text-align: center; margin-bottom: 10px;">
                    <p style="font-size: 1.05rem; color: #166534; margin: 0; font-weight: 600; line-height: 1.6;">${text}</p>
                </div>
            </div>
        `,
        confirmButtonText: 'CERRAR',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-danger-outline w-[90%] mb-10'
        }
    });
}

/**
 * Muestra una alerta de CARGA con diseño SaaS Premium (White Card)
 */
function showLoadingAlert(title, text, subtitle = '', showStopBtn = false) {
    // Asegurar estilos de spinner
    if (!document.getElementById('spin-style')) {
        const style = document.createElement('style');
        style.id = 'spin-style';
        style.innerHTML = `@keyframes spin { from { transform: rotate(0deg); } to { transform: rotate(360deg); } } .animate-spin { animation: spin 1s linear infinite; }`;
        document.head.appendChild(style);
    }

    return Swal.fire({
        padding: '0',
        background: '#fff',
        width: '450px',
        showConfirmButton: false,
        showCancelButton: showStopBtn,
        cancelButtonText: 'DETENER PROCESO',
        buttonsStyling: false,
        allowOutsideClick: false,
        customClass: {
            cancelButton: 'premium-btn-danger-outline w-[90%] mb-10'
        },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 30px; padding-bottom: 20px;">
                <div style="font-size: 3rem; margin-bottom: 15px; color: #9055FD;">
                    <svg class="animate-spin" xmlns="http://www.w3.org/2000/svg" width="56" height="56" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"><path d="M21 12a9 9 0 1 1-6.21-9.26" /></svg>
                </div>
                <h2 style="font-size: 1.4rem; font-weight: 700; color: #1e293b; margin: 0 0 5px 0;">${title}</h2>
                ${subtitle ? `<p style="font-size: 0.9rem; color: #64748b; margin-bottom: 15px;">${subtitle}</p>` : ''}
                <div style="background: #f8fafc; border: 1px solid #e2e8f0; padding: 12px; border-radius: 12px; width: 85%; text-align: center;">
                    <p style="font-size: 0.95rem; color: #64748b; margin: 0;">${text}</p>
                    <div id="swal-status" style="margin-top: 8px; font-size: 0.8rem; color: #94A3B8; font-weight: 600; text-transform: uppercase;">PREPARANDO...</div>
                    <div style="display: flex; align-items: center; justify-content: center; gap: 10px; margin-top: 12px;">
                        <div id="swal-progress" style="font-weight: 800; color: #9055FD; font-size: 0.85rem; text-transform: uppercase; letter-spacing: 0.05em;"></div>
                        <div id="swal-timer" style="background: #F1F5F9; padding: 2px 8px; border-radius: 6px; font-family: monospace; font-size: 0.85rem; color: #64748B; font-weight: 700; border: 1px solid #E2E8F0;">00:00</div>
                    </div>
                </div>
                ${showStopBtn ? `<p style="font-size: 0.75rem; color: #94A3B8; margin-top: 15px; font-weight: 500;">Pulsa el botón inferior para cancelar</p>` : ''}
            </div>
        `
    });
}

// Limpiar credenciales y formulario (Consolidado BCR)
function resetApp(preserveRuc = false) {
    console.log(`[App] Reseteando estado global (preserveRuc: ${preserveRuc})...`);

    // 1. Reset variables de estado
    if (!preserveRuc) {
        rucInput.value = '';
        localStorage.removeItem('sri_ruc');
        localStorage.removeItem('sri_pass_tmp');
    }

    selectedFiles = null;
    window.validClaves = null;
    lastAnalysisStats = null;
    currentProcessYear = null;
    currentProcessMonth = null;
    currentDominantMonth = null; // Sarah 104 Reset
    currentDownloadedClaves = []; // RESET SARAH 104
    processingMode = 'txt';
    shouldCleanup = false;

    // 2. Ocultar y limpiar secciones de UI
    const batchLabel = document.getElementById('resultsBatchLabel');
    if (batchLabel) batchLabel.textContent = 'Lote Procesado';
    if (fileInfo) fileInfo.classList.add('hidden');
    if (result) result.classList.add('hidden');
    if (resultsTable) resultsTable.classList.add('hidden');
    if (progress) progress.classList.add('hidden');
    if (initialProcessView) initialProcessView.classList.remove('hidden');
    if (taxpayerDisplay && !preserveRuc) taxpayerDisplay.classList.add('hidden');

    stopTimer(); // Detener cronómetro si estuviera corriendo

    // 3. Resetear botones y estados visuales
    processBtn.disabled = true;
    processBtn.innerText = 'PROCESAR';
    processBtn.classList.remove('btn-up-to-date');
    processBtn.style.opacity = '';
    isProcessing = false; // SEGURIDAD: Siempre liberar el UI al resetear

    if (syncPass) syncPass.value = '';
    if (syncType) syncType.value = '1'; // Reset a Factura por defecto (Sarah 104)

    // 4. Actualizar interfaz y enfocar
    updateInterfaceState();
    if (!preserveRuc) rucInput.focus();
}

clearCredsBtn.addEventListener('click', () => {
    if (isProcessing) return;
    resetApp(false);
});

// Validación de RUC y habilitación de interfaz en tiempo real
rucInput.addEventListener('input', (e) => {
    // Restringir a solo números y máximo 13 caracteres
    let val = rucInput.value.replace(/\D/g, '');
    if (val.length > 13) val = val.slice(0, 13);
    rucInput.value = val;

    // Sarah 104 Security: Si se modifica el RUC, se debe limpiar la contraseña actual
    // para evitar que se use con un RUC distinto por accidente.
    if (syncPass) syncPass.value = '';
    localStorage.removeItem('sri_pass_tmp');

    updateTaxpayerName();
    updateInterfaceState();
});

// Seleccionar Archivo TXT (SRI)
selectFileBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    try {
        isProcessing = true;
        updateInterfaceState();
        const ruc = rucInput.value;
        const files = await window.electronAPI.selectTxtFile();

        if (files) {
            try {
                // Analizar para obtener desglose
                const res = await window.electronAPI.analyzeFiles({ files, ruc });

                if (res.success === false && res.errorType === 'RUC_MISMATCH') {
                    showRucMismatchAlert(res.expectedRuc, res.foundRuc, false);
                    selectedFiles = null;
                    if (fileInfo) fileInfo.classList.add('hidden');
                    updateInterfaceState();
                    return;
                }

                if (res.totalHistorical > 0) {
                    showPeriodNotAllowedAlert(res.dominantMonth, true);
                    selectedFiles = null;
                    if (fileInfo) fileInfo.classList.add('hidden');
                    updateInterfaceState();
                    return;
                }

                if (res.totalClaves === 0) {
                    selectedFiles = [];
                    console.log('[App] No se encontraron claves nuevas en el TXT.');
                } else {
                    selectedFiles = files;
                }
                processingMode = 'txt';
                currentDominantMonth = res.dominantMonth; // Capturar mes para reporte final
                if (fileName) fileName.textContent = files.map(f => f.name).join(', ');

                // Construir desglose legible (NEW LAYOUT BCR)
                let breakdown = '';
                const labels = {
                    'Factura': 'FACTURAS',
                    'Nota de Crédito': 'NOTAS DE CRÉDITO',
                    'Nota de Débito': 'NOTAS DE DÉBITO',
                    'Comprobante de Retención': 'RETENCIONES'
                };

                for (const [tipo, counts] of Object.entries(res.stats)) {
                    const news = counts.new || 0;
                    const dups = counts.duplicate || 0;

                    if (news > 0 || dups > 0) {
                        breakdown += `
                            <div style="flex: 1; min-width: 150px; background: white; padding: 12px; border-radius: 12px; border: 1px solid #f1f5f9;">
                                <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; margin-bottom: 5px; letter-spacing: 0.05em;">${labels[tipo] || tipo.toUpperCase()}</p>
                                <div style="display: flex; align-items: baseline; gap: 8px;">
                                    <span style="font-size: 1.2rem; font-weight: 900; color: #1e293b;">${news + dups}</span>
                                    ${news > 0 ? `<span style="font-size: 0.7rem; color: #059669; font-weight: 800; background: #ecfdf5; padding: 2px 6px; border-radius: 6px;">+${news} NUEVOS</span>` : ''}
                                    ${dups > 0 ? `<span style="font-size: 0.6rem; color: #64748b; font-weight: 800; background: #f1f5f9; padding: 2px 6px; border-radius: 6px; border: 1px solid #e2e8f0;">${dups} YA REGISTRADOS</span>` : ''}
                                </div>
                            </div>`;
                    }
                }

                if (clavesCount) {
                    clavesCount.innerHTML = `
                        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px; padding-bottom: 15px; border-bottom: 1px dashed #e2e8f0;">
                            <div>
                                <p style="font-size: 0.7rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 4px;">Origen: Archivo TXT</p>
                                <p style="font-size: 1.1rem; color: #1e293b; font-weight: 900; letter-spacing: -0.01em;">
                                    ${res.totalClaves === 0
                            ? `<span style="color: #059669;">TODO AL DÍA - SIN NOVEDADES</span>`
                            : `SE PROCESARÁN <span style="color: #9055FD;">${res.totalClaves} DOCUMENTOS NUEVOS</span>`
                        }
                                </p>
                            </div>
                            <div style="text-align: right; background: #f8fafc; padding: 8px 15px; border-radius: 10px; border: 1px solid #f1f5f9;">
                                 <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">MES FISCAL</p>
                                 <p style="font-size: 1rem; color: #9055FD; font-weight: 900;">${res.dominantMonth}</p>
                            </div>
                        </div>
                        <div style="display: flex; flex-wrap: wrap; gap: 10px;">
                            ${breakdown}
                        </div>
                    `;
                }

                lastAnalysisStats = res.stats; // Guardar para el reporte final e interfaz (Sarah 104)

                if (fileInfo) fileInfo.classList.remove('hidden');
                if (result) result.classList.add('hidden');
                updateInterfaceState();
            } catch (error) {
                console.error('[App] Error al analizar archivos:', error);
                showErrorAlert(
                    'ERROR DE ANÁLISIS',
                    cleanErrorMsg(error.message) || 'El archivo seleccionado no es válido para este RUC.'
                );
                selectedFiles = null;
                if (fileInfo) fileInfo.classList.add('hidden');
                updateInterfaceState();
            }
        }
    } finally {
        isProcessing = false;
        updateInterfaceState();
    }
});


// --- Funciones de Carga de Datos ---
let shouldCleanup = false; // Flag para limpieza de archivos originales (Sync Automático)

// Función para carga automática (Usada por Sarah 104)
async function loadXmlFolderAutomated(folderPath) {
    if (!folderPath || !isRucValid()) return;

    console.log(`[App] Cargando automáticamente carpeta: ${folderPath}`);
    const files = await window.electronAPI.loadFolderFiles(folderPath);

    // Extraer AÑO y MES de la carpeta (YYYY_M)
    const folderName = folderPath.split(/[\\/]/).pop(); // Obtener última parte
    let yearArg = null;
    let monthArg = null;
    if (/^\d{4}_\d{1,2}$/.test(folderName)) {
        const parts = folderName.split('_');
        yearArg = parseInt(parts[0]);
        monthArg = parseInt(parts[1]);
    }

    if (files && files.length > 0) {
        shouldCleanup = true; // Activar limpieza post-proceso
        await processXmlFilesSelection(files, yearArg, monthArg);
    }
}

// Seleccionar Carpeta XML
selectXmlFolderBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    try {
        isProcessing = true;
        updateInterfaceState();
        const res = await window.electronAPI.selectXmlFolder();
        if (res && res.xmlFiles) {
            const files = res.xmlFiles;

            // [Sarah 104] Bloqueo tras selección manual (Image 2 logic)
            if (res.detectedRuc && res.detectedRuc !== rucInput.value.trim()) {
                await showRucMismatchAlert(rucInput.value.trim(), res.detectedRuc, true);
                return;
            }

            shouldCleanup = false;
            await processXmlFilesSelection(files);
        }
    } catch (err) {
        if (err.message && err.message.includes('ESTRUCTURA_RAIZ')) {
            const cleanMsg = err.message.split('|')[1] || err.message;
            showErrorAlert('Selección de Carpeta', cleanMsg);
        } else {
            console.error('[App] Error al seleccionar carpeta XML:', err);
            showErrorAlert('Error', err.message || 'No se pudo cargar la carpeta seleccionada.');
        }
    } finally {
        isProcessing = false;
        updateInterfaceState();
    }
});



/**
 * Lógica compartida para procesar y analizar una selección de XMLs locales
 */
async function processXmlFilesSelection(files, year = null, month = null) {
    // Set global context for processing button
    currentProcessYear = year;
    currentProcessMonth = month;
    currentDominantMonth = null; // Reset inicial
    selectedFiles = files;
    processingMode = 'xml';

    const ruc = rucInput.value;

    // UI Reset
    const syncModal = document.getElementById('sync-modal');
    const isModalActive = syncModal && !syncModal.classList.contains('hidden');

    // Si hay un modal de sincronización activo, no actualizamos el fondo todavía para evitar confusión
    if (isModalActive) {
        console.log('[App] Omitiendo actualización de UI: Sincronización en curso, pero datos actualizados.');
        return;
    }

    fileName.textContent = `Carpeta: ${files.length} archivos XML`;

    // Analizar para obtener desglose y pertenencia
    const analysis = await window.electronAPI.analyzeLocalXmls({ files, ruc });
    lastAnalysisStats = analysis.stats; // Guardar para el reporte final
    currentDominantMonth = analysis.dominantMonth; // Capturar mes del análisis
    const stats = analysis.stats; // Definir para el bucle de validación

    // --- OPTIMIZACIÓN: Solo procesar documentos nuevos ---
    // --- OPTIMIZACIÓN COMENTADA: Procesar todo para asegurar resumen consistente (Sarah 104) ---
    /*
    if (analysis.newFiles && analysis.newFiles.length > 0) {
        selectedFiles = analysis.newFiles;
        console.log(`[App] Filtrados ${files.length} -> ${selectedFiles.length} documentos nuevos.`);
    } else if (analysis.newFiles && analysis.newFiles.length === 0) {
        selectedFiles = [];
    }
    */

    // --- VALIDACIÓN PROACTIVA DE XML (Paso 2) ---
    let totalValidos = 0;
    let hasMismatch = false;

    for (const [tipo, counts] of Object.entries(stats)) {
        totalValidos += (counts.new || 0) + (counts.duplicate || 0);
        if (counts.mismatch > 0) hasMismatch = true;
    }

    if (totalValidos === 0 && hasMismatch) {
        showRucMismatchAlert(ruc, analysis.foundMismatchRuc);
        selectedFiles = null;
        fileInfo.classList.add('hidden');
        updateInterfaceState();
        return;
    }

    // NOTA: Para IMPORTAR XML (local), permitimos cualquier periodo ya que no depende de SOAP.

    // Construir desglose legible (NEW LAYOUT BCR)
    let breakdown = '';
    const labels = {
        'Factura': 'FACTURAS',
        'Nota de Crédito': 'NOTAS DE CRÉDITO',
        'Nota de Débito': 'NOTAS DE DÉBITO',
        'Comprobante de Retención': 'RETENCIONES',
        'Liquidación de Compra': 'LIQUIDACIÓN'
    };

    let totalNews = 0;
    let totalDocs = 0;

    for (const [tipo, counts] of Object.entries(stats)) {
        const news = counts.new || 0;
        const dups = (counts.duplicate || 0) + (counts.duplicate_local || 0);
        const total = news + dups;
        totalNews += news;
        totalDocs += total;

        if (total > 0) {
            // Si no hay nuevos en este tipo, lo mostramos más tenue
            const isQuiet = news === 0;
            breakdown += `
                <div style="flex: 1; min-width: 180px; background: ${isQuiet ? '#f8fafc/50' : 'white'}; padding: 12px; border-radius: 12px; border: 1px solid #f1f5f9; opacity: ${isQuiet ? '0.7' : '1'};">
                    <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; margin-bottom: 8px; letter-spacing: 0.05em;">${labels[tipo] || tipo.toUpperCase()}</p>
                    <div style="display: flex; align-items: center; gap: 8px; flex-wrap: wrap;">
                        <span style="font-size: 1.2rem; font-weight: 900; color: ${isQuiet ? '#94a3b8' : '#1e293b'};">${total}</span>
                        <div style="display: flex; gap: 4px; flex-wrap: wrap;">
                            ${news > 0 ? `<span style="font-size: 0.6rem; color: #059669; font-weight: 800; background: #ecfdf5; padding: 2px 6px; border-radius: 6px; border: 1px solid #d1fae5;">+${news} NUEVOS</span>` : ''}
                            ${dups > 0 ? `<span style="font-size: 0.6rem; color: #64748b; font-weight: 800; background: #f1f5f9; padding: 2px 6px; border-radius: 6px; border: 1px solid #e2e8f0;">${dups} YA REGISTRADOS</span>` : ''}
                        </div>
                    </div>
                </div>`;
        }
    }

    clavesCount.innerHTML = `
        <div style="display: flex; justify-content: space-between; align-items: center; margin-bottom: 20px; padding-bottom: 15px; border-bottom: 1px dashed #e2e8f0;">
            <div>
                <p style="font-size: 0.7rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 4px;">Origen: Carpeta XML</p>
                <p style="font-size: 1.1rem; color: #1e293b; font-weight: 900; letter-spacing: -0.01em;">
                    ${totalNews === 0
            ? `<span style="color: #059669;">✨ TODO AL DÍA - ${totalDocs} DOCUMENTOS EN CARPETA</span>`
            : `SE PROCESARÁN <span style="color: #9055FD;">${totalNews} DOCUMENTOS NUEVOS</span>`
        }
                </p>
            </div>
            <div style="text-align: right; background: #f8fafc; padding: 8px 15px; border-radius: 10px; border: 1px solid #f1f5f9;">
                 <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">MES FISCAL</p>
                 <p style="font-size: 1rem; color: #9055FD; font-weight: 900;">${analysis.dominantMonth || 'DESCONOCIDO'}</p>
            </div>
        </div>
        <div style="display: flex; flex-wrap: wrap; gap: 10px;">
            ${breakdown}
        </div>
    `;

    fileInfo.classList.remove('hidden');
    result.classList.add('hidden');
    updateInterfaceState();
}


let currentProcessYear = null;
let currentProcessMonth = null;
let currentDominantMonth = null; // SARAH 104 Tracking (Mes legible)
let currentDownloadedClaves = []; // SARAH 104 Tracking

// PROCESO PRINCIPAL (Generar Excel/PDF)
processBtn.addEventListener('click', async () => {
    if (isProcessing) return;
    const ruc = rucInput.value;
    if (ruc.length !== 13) {
        showErrorAlert(
            'RUC Obligatorio',
            'Por favor ingresa un RUC válido de 13 dígitos para procesar.'
        );
        return;
    }

    progress.classList.remove('hidden');
    progressText.classList.remove('hidden');
    isProcessing = true;
    updateInterfaceState();
    startTimer(); // Iniciar cronómetro para procesamiento masivo
    if (result) result.classList.add('hidden');
    if (resultsTable) resultsTable.classList.add('hidden');
    if (initialProcessView) initialProcessView.classList.remove('hidden');

    const startTime = Date.now();

    try {
        let response;
        if (processingMode === 'txt') {
            response = await window.electronAPI.processTxt({
                files: selectedFiles,
                ruc,
                skipPdf: !pdfToggle.checked
            });
        } else {
            response = await window.electronAPI.processLocalXmls({
                files: selectedFiles,
                ruc,
                cleanup: shouldCleanup,
                year: currentProcessYear,
                month: currentProcessMonth,
                forcedNewKeys: currentDownloadedClaves,
                skipPdf: !pdfToggle.checked
            });
        }

        const endTime = Date.now();
        const durationSeconds = (endTime - startTime) / 1000;
        const minutes = Math.floor(durationSeconds / 60);
        const seconds = Math.floor(durationSeconds % 60);
        const durationFormatted = minutes > 0 ? `${minutes}m ${seconds}s` : `${durationSeconds.toFixed(1)}s`;

        progress.classList.add('hidden');
        processBtn.disabled = false;

        if (response.success) {
            // --- MEJORA UX: Deshabilitar tras éxito ---
            processBtn.disabled = true;
            if (response.newCount === 0) {
                processBtn.innerText = 'TODO AL DÍA';
                processBtn.classList.add('btn-up-to-date');
                processBtn.style.opacity = '1';
            } else {
                processBtn.innerText = 'COMPLETADO';
                processBtn.classList.remove('btn-up-to-date');
                processBtn.style.opacity = '0.7';
            }

            const eStats = response.excelStats || {};
            const pStats = eStats.processedStats || {};
            const dStats = eStats.duplicateStats || {};
            console.log('[App] RAW STATS RECEIVED:', { eStats, pStats, dStats });

            // Construir filas de la tabla (Consolidado Sarah 104)
            let rowsHtml = '';
            // Unión de tipos detectados en el procesamiento y en el análisis previo
            const allTypes = new Set([
                ...Object.keys(pStats),
                ...Object.keys(dStats),
                ...(lastAnalysisStats ? Object.keys(lastAnalysisStats) : [])
            ]);

            allTypes.forEach(tipo => {
                const news = pStats[tipo] || 0;
                let dups = dStats[tipo] || 0;

                // Si el proceso no vió duplicados pero el análisis inicial sí, los recuperamos
                // (Esto es útil si el proceso solo recibió un subconjunto de archivos)
                if (lastAnalysisStats && lastAnalysisStats[tipo]) {
                    const analysisDups = (lastAnalysisStats[tipo].duplicate || 0) + (lastAnalysisStats[tipo].duplicate_local || 0);
                    if (dups === 0 && analysisDups > 0) dups = analysisDups;
                }

                if (news > 0 || dups > 0) {
                    const isQuiet = news === 0;
                    rowsHtml += `
                        <tr class="border-b border-slate-50" style="opacity: ${isQuiet ? '0.6' : '1'}">
                            <td class="py-4 text-slate-500 font-bold uppercase text-[10px] tracking-wide">${tipo}</td>
                            <td class="py-4 text-right">
                                ${news > 0
                            ? `<span class="bg-emerald-50 text-emerald-600 px-3 py-1 rounded-lg font-black text-xs">+${news}</span>`
                            : `<span class="text-slate-300 font-bold text-xs">--</span>`
                        }
                            </td>
                            <td class="py-4 text-right">
                                <span class="text-slate-400 font-black text-xs">${dups}</span>
                                <div style="font-size: 8px; color: #94a3b8; font-weight: 800; margin-top: 2px;">EXISTENTES</div>
                            </td>
                        </tr>`;
                }
            });

            const isUpToDate = (response.newCount === 0 || eStats.newCount === 0);

            // Actualizar Estadísticas en los campos del Paso 3
            if (isUpToDate) {
                document.getElementById('statsDocs').textContent = 'AL DÍA';
                document.getElementById('statsDocs').style.color = '#10B981';
            } else {
                document.getElementById('statsDocs').textContent = `+${eStats.newCount || 0}`;
                document.getElementById('statsDocs').style.color = '#00BA53'; // Éxito original
            }
            document.getElementById('statsTime').textContent = durationFormatted;
            const statsPathEl = document.getElementById('statsPath');
            if (statsPathEl) statsPathEl.textContent = response.xmlFolder || 'N/A';

            // Actualizar Tabla de Desglose
            const tableBody = document.getElementById('tableBody');
            tableBody.innerHTML = rowsHtml;

            // Actualizar Label de Mes en la tabla (Sarah 104)
            const batchLabel = document.getElementById('resultsBatchLabel');
            if (batchLabel && currentDominantMonth) {
                batchLabel.textContent = `PERIODO: ${currentDominantMonth}`;
            }

            // Mostrar/Ocultar Vistas (BCR: Hide preview, show results)
            if (initialProcessView) initialProcessView.classList.add('hidden');
            if (fileInfo) fileInfo.classList.add('hidden');
            if (result) result.classList.remove('hidden');
            if (resultsTable) {
                resultsTable.classList.remove('hidden');
                // Auto-scroll to results for better UX
                resultsTable.scrollIntoView({ behavior: 'smooth', block: 'start' });
            }

            // Cleanup: Use a single listener for the folder button
            const openFolderBtn = document.getElementById('openFolderBtn');
            if (openFolderBtn) {
                const newBtn = openFolderBtn.cloneNode(true);
                openFolderBtn.parentNode.replaceChild(newBtn, openFolderBtn);
                newBtn.addEventListener('click', () => {
                    if (isProcessing) return;
                    window.electronAPI.openExcelFolder(response.excelPath || response.path);
                    resetApp(true);
                });
            }
        } else {
            const errorMsg = cleanErrorMsg(response.error);

            if (errorMsg.includes('EBUSY')) {
                showErrorAlert(
                    'Archivo en Uso',
                    'El archivo Excel está abierto en otro programa.',
                    'Por favor, <b>cierra Excel</b> y vuelve a intentar el procesamiento.'
                );
            } else if (!checkAndHandleRucMismatch(errorMsg)) {
                showErrorAlert('Error en Procesamiento', errorMsg);
            }

            if (result) result.classList.add('hidden');
        }
    } finally {
        isProcessing = false;
        progress.classList.add('hidden');
        updateInterfaceState();
        stopTimer(); // Detener cronómetro
    }
});


// HERRAMIENTA: Renombrar XMLs
renameXmlsBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    try {
        isProcessing = true;
        updateInterfaceState();

        const resSelect = await window.electronAPI.selectFolder();
        if (!resSelect) return;
        const selectedPath = resSelect.folderPath;
        if (!selectedPath) {
            isProcessing = false;
            updateInterfaceState();
            return;
        }

        showLoadingAlert(
            'Renombrando...',
            'Por favor espera mientras procesamos los archivos.'
        );

        const res = await window.electronAPI.renameXmls({
            folderPath: selectedPath,
            ruc: rucInput.value
        });

        if (res.success) {
            let breakdown = '';
            if (res.types && Object.keys(res.types).length > 0) {
                const details = Object.entries(res.types)
                    .map(([tipo, qty]) => `
                        <div style="display: flex; justify-content: space-between; padding: 4px 0; border-bottom: 1px dashed #e2e8f0;">
                            <span style="font-size: 0.8rem; color: #64748b; font-weight: 600;">${tipo.toUpperCase()}:</span>
                            <b style="color: #9055FD; font-size: 0.85rem;">${qty}</b>
                        </div>
                    `).join('');

                breakdown = `
                    <div style="margin-top: 15px; background: #fff; padding: 12px; border-radius: 12px; border: 1px solid #e2e8f0; width: 100%;">
                        ${details}
                    </div>
                `;
            }

            Swal.close();
            const stats = res;
            let breakdownHtml = '';
            if (stats.scannedTypes && Object.keys(stats.scannedTypes).length > 0) {
                const rows = Object.entries(stats.scannedTypes)
                    .sort((a, b) => a[0].localeCompare(b[0]))
                    .map(([label, qty]) => {
                        const icon = `<span class="material-symbols-outlined" style="font-size: 1.25rem; color: #10b981; font-weight: 800;">task_alt</span>`;
                        return `<tr style="border-bottom: 1px solid #f1f5f9;"><td style="padding: 10px 0; text-align: left;"><div style="display: flex; align-items: center; gap: 10px;">${icon}<span style="font-size: 0.8rem; color: #475569; font-weight: 600; text-transform: uppercase;">${label}</span></div></td><td style="padding: 10px 0; text-align: right;"><b style="font-size: 1rem; color: #1e293b;">${qty}</b></td></tr>`;
                    }).join('');
                breakdownHtml = `<div style="margin-top: 15px; width: 100%; animation: slideUp 0.4s ease-out;"><p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 5px; text-align: left;">Estructura de XMLs:</p><table style="width: 100%; border-collapse: collapse;">${rows}</table></div>`;
            }
            Swal.fire({
                width: '550px', padding: '0', background: '#fff', showConfirmButton: true, confirmButtonText: 'ENTENDIDO',
                buttonsStyling: false, customClass: { confirmButton: 'premium-btn-primary w-[300px] mb-8' },
                html: `
                    <div style="overflow: hidden; border-radius: 15px;">
                        <div style="background: #6d28d9; padding: 40px 20px; text-align: center;">
                            <div style="color: #fff; margin-bottom: 10px;">
                                <span class="material-symbols-outlined" style="font-size: 4rem; font-weight: 800;">sell</span>
                            </div>
                            <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; text-transform: uppercase;">RENOMBRADO EXITOSO</h2>
                            <p style="color: rgba(255,255,255,0.7); margin-top: 5px; font-size: 0.8rem;">GESTIÓN DE METADATOS CIROTAX</p>
                        </div>
                        <div style="padding: 30px; color: #334155; text-align: center;">
                            <div style="background: #f8fafc; border-radius: 20px; padding: 20px; border: 1px solid #f1f5f9; margin-bottom: 20px;"><p style="margin: 0; font-size: 1rem; color: #1e293b;">Se han procesado <b>${stats.scanned}</b> archivos XML con éxito.</p></div>
                            <div style="display: flex; justify-content: space-around; gap: 15px; margin-bottom: 10px;">
                                <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;"><span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">ESCANEADOS</span><b style="font-size: 1.5rem; color: #1e293b;">${stats.scanned}</b></div>
                                <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;"><span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">RENOMBRADOS</span><b style="font-size: 1.5rem; color: #9055FD;">${stats.renamed}</b></div>
                            </div>
                            ${breakdownHtml}
                        </div>
                    </div>
                `
            });
        } else {
            if (!checkAndHandleRucMismatch(res.error)) {
                showErrorAlert('Error al Renombrar', res.error);
            }
        }
    } catch (error) {
        if (!checkAndHandleRucMismatch(error.message)) {
            showErrorAlert('Error Fatal', 'No se pudo completar el proceso de renombrado.');
        }
    } finally {
        isProcessing = false;
        updateInterfaceState();
    }
});

// HERRAMIENTA: Comparar TXT vs Carpeta
compareTxtBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    try {
        isProcessing = true;
        updateInterfaceState();

        const txtFiles = await window.electronAPI.selectTxtFile();
        if (!txtFiles || txtFiles.length === 0) {
            isProcessing = false;
            updateInterfaceState();
            return;
        }

        const resSelect = await window.electronAPI.selectFolder();
        if (!resSelect) return;
        const folderPath = resSelect.folderPath;
        if (!folderPath) {
            isProcessing = false;
            updateInterfaceState();
            return;
        }

        showLoadingAlert(
            'Comparando...',
            'Escaneando archivos para encontrar faltantes.'
        );

        async function executeComparison(isForced = false) {
            const res = await window.electronAPI.compareTxtFolder({
                txtPaths: txtFiles.map(f => f.filePath),
                folderPath,
                ruc: rucInput.value,
                force: isForced
            });

            if (res.success) {
                // --- BLINDAJE DE SEGURIDAD (Lockdown Día 7) BCR ---
                if (res.totalHistorical > 0) {
                    showPeriodNotAllowedAlert(res.dominantMonth, false);
                    return;
                }

                await showComparisonResults(res);
            } else {
                if (res.error && res.error.includes('RUC_MISMATCH')) {
                    const [_, expected, found, type] = res.error.split('|');
                    showRucMismatchAlert(expected, found, type === 'folder');
                } else {
                    showErrorAlert('Error en Comparación', res.error);
                }
            }
        }

        await executeComparison(false);
    } finally {
        isProcessing = false;
        updateInterfaceState();
    }
});

/**
 * Muestra el modal de resultados de la comparación
 */
async function showComparisonResults(res) {
    let missingHtml = '';
    const hasMissing = res.missingCount > 0;

    if (hasMissing) {
        missingHtml = `
            <div style="margin-top: 10px; max-height: 150px; overflow-y: auto; text-align: left; font-size: 0.8em; background: #fff5f5; padding: 10px; border: 1px solid #feb2b2; margin-bottom: 10px;">
                <strong>claves faltantes:</strong><br>
                ${res.missing.map(c => `<span style="font-family:monospace">${c}</span>`).join('<br>')}
            </div>
        `;
    }

    const headerColor = hasMissing ? '#f59e0b' : '#6d28d9';
    const headerIcon = hasMissing ? 'warning' : 'task_alt';
    const headerTitle = 'COMPARACIÓN FINALIZADA';
    const subTitle = hasMissing ? 'SE DETECTARON DOCUMENTOS FALTANTES' : '¡TU CARPETA ESTÁ COMPLETA Y AL DÍA!';

    Swal.fire({
        padding: '0',
        background: '#fff',
        width: '550px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
        hideClass: { popup: 'animate__animated animate__fadeOut animate__faster' },
        html: `
            <div style="overflow: hidden; border-radius: 15px;">
                <div style="background: ${headerColor}; padding: 35px 20px; text-align: center;">
                    <div style="color: #fff; margin-bottom: 10px;">
                        <span class="material-symbols-outlined" style="font-size: 4rem; font-weight: 800;">${headerIcon}</span>
                    </div>
                    <h2 style="color: #fff; margin: 0; font-size: 1.3rem; font-weight: 900; letter-spacing: 0.05em; text-transform: uppercase;">${headerTitle}</h2>
                    <p style="color: rgba(255,255,255,0.85); margin-top: 5px; font-size: 0.75rem; font-weight: 600; text-transform: uppercase; letter-spacing: 0.1em;">${subTitle}</p>
                </div>

                <div style="padding: 30px; color: #334155;">
                    <!-- Cards de Resumen -->
                    <div style="display: flex; gap: 15px; margin-bottom: 20px;">
                        <div style="flex: 1; padding: 15px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 16px; text-align: center;">
                            <div style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.05em;">En TXT (SRI)</div>
                            <div style="font-size: 1.8rem; font-weight: 900; color: #1e293b; margin-top: 5px;">${res.totalTxt}</div>
                        </div>
                        <div style="flex: 1; padding: 15px; background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 16px; text-align: center;">
                            <div style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.05em;">En Carpeta Local</div>
                            <div style="font-size: 1.8rem; font-weight: 900; color: #1e293b; margin-top: 5px;">${res.foundCount}</div>
                        </div>
                    </div>

                    <!-- Diferencia Destacada -->
                    <div style="background: ${hasMissing ? '#fff7ed' : '#f0fdf4'}; border: 2px dashed ${hasMissing ? '#fbbf24' : '#10b981'}; border-radius: 16px; padding: 15px; text-align: center; margin-bottom: 20px;">
                        <div style="display: flex; align-items: center; justify-content: center; gap: 10px;">
                            <span class="material-symbols-outlined" style="color: ${hasMissing ? '#d97706' : '#10b981'}; font-weight: 800;">${hasMissing ? 'error' : 'check_circle'}</span>
                            <span style="font-size: 0.95rem; font-weight: 800; color: ${hasMissing ? '#d97706' : '#166534'};">
                                DIFERENCIA: ${res.missingCount} FALTANTES
                            </span>
                        </div>
                    </div>

                    ${res.stats ? `
                        <div style="margin-top: 20px; width: 100%;">
                            <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 8px; text-align: left;">Desglose por Tipo (SRI):</p>
                            <div style="max-height: 200px; overflow-y: auto;">
                                <table style="width: 100%; border-collapse: collapse;">
                                    ${Object.entries(res.stats)
                    .filter(([_, counts]) => (counts.new || 0) + (counts.duplicate || 0) > 0)
                    .map(([tipo, counts]) => `
                                            <tr style="border-bottom: 1px solid #f1f5f9;">
                                                <td style="padding: 10px 0; text-align: left;">
                                                    <div style="display: flex; align-items: center; gap: 10px;">
                                                        <span class="material-symbols-outlined" style="font-size: 1.1rem; color: #9055FD; font-weight: 800;">subdirectory_arrow_right</span>
                                                        <span style="font-size: 0.75rem; color: #475569; font-weight: 700; text-transform: uppercase;">${tipo}</span>
                                                    </div>
                                                </td>
                                                <td style="padding: 10px 0; text-align: right;">
                                                    <b style="font-size: 0.85rem; color: #1e293b;">${(counts.new || 0) + (counts.duplicate || 0)}</b>
                                                </td>
                                            </tr>
                                        `).join('')}
                                </table>
                            </div>
                        </div>
                    ` : ''}

                    ${missingHtml}
                    
                    <p style="margin-top: 25px; font-size: 0.75rem; color: #64748b; font-style: italic; line-height: 1.4; text-align: center;">
                        ${hasMissing ? 'Se recomienda descargar los documentos faltantes para sincronizar la contabilidad.' : 'Tu información está sincronizada con el portal del SRI.'}
                    </p>
                </div>
            </div>
        `,
        showCancelButton: hasMissing === true,
        confirmButtonText: hasMissing ? 'DESCARGAR FALTANTES' : 'ENTENDIDO',
        cancelButtonText: 'CERRAR',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-primary w-[250px] mb-8',
            cancelButton: hasMissing ? 'premium-btn-danger-outline w-[250px] mb-8 ml-2' : 'hidden'
        }
    }).then(async (result) => {
        if (result.isConfirmed && hasMissing) {
            const ruc = rucInput.value;

            showLoadingAlert(
                'Descargando Faltantes...',
                'Iniciando conexión con SRI...'
            );

            const downloadRes = await window.electronAPI.downloadSpecificXmls({
                claves: res.missing,
                ruc
            });

            if (downloadRes.success) {
                let downloadBreakdown = '';
                const dLabels = {
                    'Factura': 'Facturas',
                    'Nota de Crédito': 'N/Crédito',
                    'Nota de Débito': 'N/Débito',
                    'Comprobante de Retención': 'Retenciones'
                };

                if (downloadRes.stats) {
                    for (const [tipo, count] of Object.entries(downloadRes.stats)) {
                        if (count > 0) {
                            downloadBreakdown += `<li>${dLabels[tipo] || tipo}: <b>${count}</b></li>`;
                        }
                    }
                }

                Swal.fire({
                    padding: '0',
                    background: '#fff',
                    width: '480px',
                    showConfirmButton: true,
                    confirmButtonText: 'ABRIR CARPETA',
                    showCancelButton: true,
                    cancelButtonText: 'CERRAR',
                    buttonsStyling: false,
                    showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
                    hideClass: { popup: 'animate__animated animate__fadeOut animate__faster' },
                    customClass: {
                        confirmButton: 'premium-btn-primary w-[180px] mb-8',
                        cancelButton: 'premium-btn-danger-outline w-[180px] mb-8 ml-3'
                    },
                    html: `
                        <div style="overflow: hidden; border-radius: 15px;">
                            <!-- Header Success -->
                            <div style="background: #10b981; padding: 40px 20px; text-align: center;">
                                <div style="color: #fff; margin-bottom: 15px;">
                                    <span class="material-symbols-outlined" style="font-size: 4.5rem; font-weight: 800;">cloud_done</span>
                                </div>
                                <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; letter-spacing: 0.05em; text-transform: uppercase;">DESCARGA COMPLETADA</h2>
                                <p style="color: rgba(255,255,255,0.85); margin-top: 5px; font-size: 0.8rem; font-weight: 500;">SINCRONIZACIÓN EXITOSA</p>
                            </div>

                            <div style="padding: 30px; text-align: center; color: #334155;">
                                <p style="font-size: 1rem; color: #1e293b; font-weight: 600; margin-bottom: 20px;">
                                    Se han procesado <b>${downloadRes.downloaded}</b> documentos correctamente.
                                </p>
                                
                                <div style="background: #f0fdf4; border: 1px solid #dcfce7; border-radius: 16px; padding: 20px; text-align: left;">
                                    ${Object.entries(downloadRes.stats || {}).filter(([_, count]) => count > 0).map(([tipo, count]) => `
                                        <div style="display: flex; justify-content: space-between; align-items: center; padding: 10px 0; border-bottom: 1px solid #dcfce7;">
                                            <div style="display: flex; align-items: center; gap: 8px;">
                                                <span class="material-symbols-outlined" style="font-size: 1.1rem; color: #10b981; font-weight: 800;">task_alt</span>
                                                <span style="font-size: 0.75rem; font-weight: 700; color: #166534; text-transform: uppercase;">${dLabels[tipo] || tipo}</span>
                                            </div>
                                            <b style="font-size: 1rem; color: #166534;">${count}</b>
                                        </div>
                                    `).join('') || '<p style="text-align:center; color:#166534; margin:0;">Proceso finalizado sin detalles específicos.</p>'}
                                </div>

                                <p style="margin-top: 25px; font-size: 0.75rem; color: #64748b; line-height: 1.5; font-style: italic;">
                                    El reporte consolidado y los RIDES (PDF) han sido generados en la ruta de trabajo del cliente.
                                </p>
                            </div>
                        </div>
                    `
                }).then((clickRes) => {
                    if (clickRes.isConfirmed && downloadRes.excelPath) {
                        window.electronAPI.openExcelFolder(downloadRes.excelPath);
                    }
                });
            } else {
                showErrorAlert('Error en Descarga', downloadRes.error || 'No se pudo completar la descarga de los archivos pendientes');
            }
        }
    });
}

// HERRAMIENTA: Quitar Duplicados
removeDuplicatesBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    let dupInterval = null; // Declared here
    try {
        isProcessing = true;
        updateInterfaceState();

        const resSelect = await window.electronAPI.selectFolder();
        if (!resSelect) return;
        const folderPath = resSelect.folderPath;
        if (!folderPath) {
            isProcessing = false;
            updateInterfaceState();
            return;
        }

        showLoadingAlert(
            'Consulta de Duplicados',
            'Buscando comprobantes repetidos...',
            'Verificando claves y firmas digitales'
        );

        // Cronómetro en tiempo real para el modal (Sarah 104)
        let dupTimerStart = Date.now();
        dupInterval = setInterval(() => { // Assignment to declared variable
            const elapsed = Date.now() - dupTimerStart;
            const minutes = Math.floor(elapsed / 60000);
            const seconds = Math.floor((elapsed % 60000) / 1000);
            const timerEl = document.getElementById('swal-timer');
            if (timerEl) {
                timerEl.textContent = `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
            }
        }, 1000);

        const res = await window.electronAPI.removeDuplicates({
            folderPath,
            ruc: rucInput.value
        });

        // clearInterval(dupInterval); // Removed from here

        if (res.success) {
            Swal.close();

            const stats = res.stats;
            const hasDuplicates = stats.removed > 0;

            let breakdownHtml = '';

            // Construir tabla de Estructura Final (SIEMPRE VISIBLE como pidió el usuario)
            if (stats.scannedTypes && Object.keys(stats.scannedTypes).length > 0) {
                const rows = Object.entries(stats.scannedTypes)
                    .sort((a, b) => a[0].localeCompare(b[0]))
                    .map(([label, qty]) => {
                        const isReno = label.includes('RENOMBRADOS');
                        const icon = `<span class="material-symbols-outlined" style="font-size: 1.25rem; color: #10b981; font-weight: 800;">task_alt</span>`;
                        const color = isReno ? '#9055FD' : '#64748b';

                        // Ver si hubo limpieza en esta categoría
                        const cleanCount = stats.types[label] || 0;
                        const cleanBadge = cleanCount > 0 ? `<span style="background: #fee2e2; color: #ef4444; font-size: 0.65rem; padding: 2px 6px; border-radius: 4px; border: 1px solid #fecaca; margin-left: 5px;">-${cleanCount}</span>` : '';

                        return `
                            <tr style="border-bottom: 1px solid #f1f5f9;">
                                <td style="padding: 10px 0; text-align: left;">
                                    <div style="display: flex; align-items: center; gap: 10px;">
                                        <span class="material-symbols-outlined" style="font-size: 1.25rem; color: #10b981; font-weight: 800;">task_alt</span>
                                        <span style="font-size: 0.8rem; color: #475569; font-weight: 600; text-transform: uppercase;">${label}</span>
                                    </div>
                                </td>
                                <td style="padding: 10px 0; text-align: right;">
                                    <div style="display: flex; align-items: center; justify-content: flex-end;">
                                        <b style="font-size: 0.95rem; color: #1e293b;">${qty}</b>
                                        ${cleanBadge}
                                    </div>
                                </td>
                            </tr>
                        `;
                    }).join('');

                breakdownHtml = `
                    <div style="margin-top: 15px; width: 100%; animation: slideUp 0.4s ease-out;">
                        <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 5px; text-align: left;">Estructura Actual de Documentos:</p>
                        <table style="width: 100%; border-collapse: collapse;">
                            ${rows}
                        </table>
                    </div>
                `;
            }

            const headerIcon = hasDuplicates ? '✨' : '🛡️';
            const headerTitle = hasDuplicates ? 'OPTIMIZACIÓN EXITOSA' : 'SISTEMA ORGANIZADO';
            const headerColor = hasDuplicates ? '#9333ea' : '#059669';
            const summaryText = hasDuplicates
                ? `Se han eliminado <b>${stats.removed}</b> archivos duplicados para optimizar el almacenamiento.`
                : `Tu estructura de archivos está <b>perfectamente organizada</b> y no requiere limpieza.`;

            Swal.fire({
                width: '550px',
                padding: '0',
                background: '#fff',
                showConfirmButton: true,
                confirmButtonText: 'ENTENDIDO',
                buttonsStyling: false,
                customClass: { confirmButton: 'premium-btn-primary w-[300px] mb-8' },
                showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
                hideClass: { popup: 'animate__animated animate__fadeOut animate__faster' },
                html: `
                    <div style="overflow: hidden; border-radius: 15px;">
                        <div style="background: #6d28d9; padding: 40px 20px; position: relative; text-align: center;">
                            <div style="color: #fff; margin-bottom: 10px;">
                                <span class="material-symbols-outlined" style="font-size: 4rem; font-weight: 800;">verified_user</span>
                            </div>
                            <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; letter-spacing: 0.05em; text-transform: uppercase;">${headerTitle}</h2>
                            <p style="color: rgba(255,255,255,0.7); margin-top: 5px; font-size: 0.8rem; font-weight: 500;">ASISTENTE DE ALMACENAMIENTO CIROTAX</p>
                        </div>
                        <div style="padding: 30px; color: #334155; text-align: center;">
                            <div style="background: #f8fafc; border-radius: 20px; padding: 20px; border: 1px solid #f1f5f9; margin-bottom: 20px;">
                                <p style="margin: 0; font-size: 1rem; color: #1e293b; line-height: 1.6;">${summaryText}</p>
                            </div>
                            <div style="display: flex; justify-content: space-around; gap: 15px; margin-bottom: 10px;">
                                <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;">
                                    <div style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">Escaneados</div>
                                    <div style="font-size: 1.8rem; font-weight: 900; color: #334155;">${stats.scanned}</div>
                                </div>
                                <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;">
                                    <div style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">Eliminados</div>
                                    <div style="font-size: 1.8rem; font-weight: 900; color: ${hasDuplicates ? '#9055FD' : '#059669'};">${stats.removed}</div>
                                </div>
                            </div>
                            ${breakdownHtml}
                            <p style="margin-top: 25px; font-size: 0.75rem; color: #64748b; font-style: italic; line-height: 1.4;">
                                <b>Nota:</b> El sistema mantiene la separación entre originales y renombrados según su preferencia.
                            </p>
                        </div>
                    </div>
                `
            });
        } else {
            if (!checkAndHandleRucMismatch(res.error)) {
                showErrorAlert('Error en Limpieza', res.error, 'No se pudo completar la eliminación de duplicados');
            }
        }
    } finally {
        if (dupInterval) clearInterval(dupInterval);
        isProcessing = false;
        updateInterfaceState();
    }
});

// HERRAMIENTA: Buscar Anulados
checkAnnulledBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    let valInterval = null;
    try {
        isProcessing = true;
        updateInterfaceState();

        const resSelect = await window.electronAPI.selectFolder();
        if (!resSelect) return;
        const folderPath = resSelect.folderPath;
        if (!folderPath) {
            isProcessing = false;
            updateInterfaceState();
            return;
        }


        showLoadingAlert(
            'Validación SRI',
            'Iniciando consulta masiva de estados...',
            'Verificando validez legal de tus documentos',
            true // Mostrar botón DETENER
        ).then((result) => {
            if (result.dismiss === Swal.DismissReason.cancel) {
                console.log('[App] 🛑 Cancelación solicitada por el usuario.');
                window.electronAPI.stopCheckAnnulled();
            }
        });

        startTimer();
        const res = await window.electronAPI.checkAnnulled({
            folderPath,
            ruc: rucInput.value
        });

        const startTime = timerStart; // Usar el inicio del timer global

        const endTime = Date.now();
        const durationSeconds = (endTime - startTime) / 1000;
        const mins = Math.floor(durationSeconds / 60);
        const secs = (durationSeconds % 60).toFixed(1);
        const durationFormatted = mins > 0 ? `${mins}m ${secs}s` : `${secs}s`;

        if (res.success) {
            const { total, processed, annulledCount, discrepancies, stats, skippedCount, skippedMonth } = res.result;
            if (skippedCount > 0 && annulledCount === 0) {
                Swal.fire({
                    padding: '0',
                    background: '#fff',
                    width: '500px',
                    allowOutsideClick: false,
                    showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
                    title: '',
                    html: `
                        <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                            <div style="width: 80px; height: 80px; background: #FFF1F2; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #FFE4E6; color: #E11D48;">
                                <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">error</span>
                            </div>
                            <h2 style="font-size: 1.6rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; letter-spacing: -0.01em; text-transform: uppercase;">PERIODO NO PERMITIDO</h2>
                            
                            <div style="background: #FFF1F2; border: 1px solid #FFE4E6; padding: 25px; border-radius: 20px; width: 90%; margin-bottom: 20px; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.02); text-align: center;">
                                <p style="margin-bottom: 15px; font-weight: 600; font-size: 0.95rem; color: #E11D48; line-height: 1.5;">La carpeta contiene documentos de meses anteriores.</p>
                                <div style="background: white; padding: 15px; border-radius: 12px; border: 1px solid #FFE4E6;">
                                    <p style="font-size: 0.85rem; color: #E11D48; font-weight: 800; margin: 0; text-transform: uppercase;">MES DETECTADO: ${skippedMonth}</p>
                                </div>
                            </div>
                            <p style="font-size: 0.85rem; color: #E11D48; padding: 0 35px; line-height: 1.6; text-align: center; font-weight: 600;">
                                Tras el día 7 del mes actual, el SRI solo permite consultas masivas del mes en curso.
                            </p>
                        </div>
                    `,
                    confirmButtonText: 'ENTENDIDO',
                    buttonsStyling: false,
                    customClass: {
                        confirmButton: 'premium-btn-danger-outline w-[90%] mb-10'
                    }
                });
                return;
            }

            if (annulledCount === 0) {
                let breakdown = '';
                if (stats && Object.keys(stats).length > 0) {
                    const sortedEntries = Object.entries(stats)
                        .filter(([_, counts]) => (counts.new || 0) + (counts.duplicate || 0) > 0)
                        .sort((a, b) => ((b[1].new || 0) + (b[1].duplicate || 0)) - ((a[1].new || 0) + (a[1].duplicate || 0)));

                    if (sortedEntries.length > 0) {
                        const details = sortedEntries.map(([tipo, counts]) => {
                            const qty = (counts.new || 0) + (counts.duplicate || 0);
                            return `
                                <div style="display: flex; justify-content: space-between; padding: 4px 0; border-bottom: 1px dashed #e2e8f0;">
                                    <span style="font-size: 0.8rem; color: #64748b; font-weight: 600;">${tipo.toUpperCase()}:</span>
                                    <b style="color: #9055FD; font-size: 0.85rem;">${qty}</b>
                                </div>`;
                        }).join('');

                        breakdown = `
                            <div style="margin-top: 15px; background: #fff; padding: 12px; border-radius: 12px; border: 1px solid #e2e8f0; width: 100%;">
                                ${details}
                            </div>
                        `;
                    }
                }

                const timeBadge = `
                    <div style="margin-top: 15px; display: flex; align-items: center; justify-content: center; gap: 6px; background: #F8FAFC; padding: 6px 12px; border-radius: 99px; border: 1px solid #E2E8F0; width: fit-content; margin-left: auto; margin-right: auto;">
                        <span class="material-symbols-outlined" style="font-size: 14px; color: #94A3B8;">timer</span>
                        <span style="font-size: 0.75rem; color: #64748B; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em;">Tiempo: ${durationFormatted}</span>
                    </div>
                `;

                showSuccessAlert(
                    '¡Todo Autorizado!',
                    `Se validaron <b>${processed}</b> documentos y todos están autorizados en el SRI.${breakdown}${timeBadge}`,
                    'Consistencia legal verificada correctamente'
                );
            } else {
                const timeBadgeErr = `
                    <div style="margin-top: 10px; display: flex; flex-direction: column; gap: 10px; align-items: center;">
                        ${skippedCount > 0 ? `
                        <div style="display: flex; align-items: center; justify-content: center; gap: 6px; background: #FFFBEB; padding: 6px 12px; border-radius: 99px; border: 1px solid #FEF3C7; width: fit-content;">
                            <span class="material-symbols-outlined" style="font-size: 14px; color: #D97706;">history</span>
                            <span style="font-size: 0.75rem; color: #92400E; font-weight: 700; text-transform: uppercase;">${skippedCount} saltados por antigüedad</span>
                        </div>` : ''}
                        <div style="display: flex; align-items: center; justify-content: center; gap: 6px; background: #FFF7ED; padding: 6px 12px; border-radius: 99px; border: 1px solid #FFEDD5; width: fit-content;">
                            <span class="material-symbols-outlined" style="font-size: 14px; color: #FB923C;">timer</span>
                            <span style="font-size: 0.75rem; color: #9A3412; font-weight: 700; text-transform: uppercase; letter-spacing: 0.05em;">Validado en: ${durationFormatted}</span>
                        </div>
                    </div>
                `;

                let tableHtml = `
                    <div style="background: #fff; padding: 15px; border-radius: 12px; border: 1px solid #fed7aa; width: 95%; margin: 10px auto;">
                        <p style="color: #9a3412; font-weight: bold; margin-bottom: 10px; font-size: 0.95em;">Se detectaron ${annulledCount} discrepancias:</p>
                        <div style="max-height: 250px; overflow-y: auto; font-size: 0.8em; border: 1px solid #e2e8f0; border-radius: 8px;">
                            <table style="width:100%; border-collapse: collapse;">
                                <thead style="position: sticky; top: 0; background: #f8fafc; z-index: 1;">
                                    <tr>
                                        <th style="padding: 10px; border-bottom: 1px solid #e2e8f0; text-align: left; color: #64748b;">ARCHIVO</th>
                                        <th style="padding: 10px; border-bottom: 1px solid #e2e8f0; text-align: left; color: #64748b;">ESTADO</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    ${discrepancies.map(d => `
                                        <tr>
                                            <td style="padding: 8px 10px; border-bottom: 1px solid #f1f5f9; color: #1e293b;">${d.archivo}</td>
                                            <td style="padding: 8px 10px; border-bottom: 1px solid #f1f5f9; color: #ef4444; font-weight: bold;">${d.estado}</td>
                                        </tr>
                                    `).join('')}
                                </tbody>
                            </table>
                        </div>
                    </div>
                    ${timeBadgeErr}
                `;
                Swal.fire({
                    padding: '0',
                    background: '#fff',
                    width: '600px',
                    allowOutsideClick: false,
                    showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
                    title: '',
                    html: `
                        <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 25px; padding-bottom: 15px;">
                            <div style="font-size: 3rem; margin-bottom: 15px; color: #f59e0b;">
                                <svg xmlns="http://www.w3.org/2000/svg" width="56" height="56" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M10.29 3.86L1.82 18a2 2 0 0 0 1.71 3h16.94a2 2 0 0 0 1.71-3L13.71 3.86a2 2 0 0 0-3.42 0z"></path><line x1="12" y1="9" x2="12" y2="13"></line><line x1="12" y1="17" x2="12.01" y2="17"></line></svg>
                            </div>
                            <h2 style="font-size: 1.4rem; font-weight: 700; color: #1e293b; margin: 0 0 5px 0;">Discrepancias Encontradas</h2>
                            <p style="font-size: 0.9rem; color: #64748b; margin-bottom: 5px;">Existen documentos anulados o no autorizados</p>
                            ${tableHtml}
                            <p style="font-size: 0.8rem; color: #64748b; padding: 0 25px; text-align: center;">
                                Se recomienda revisar estos archivos en el portal del SRI.
                            </p>
                        </div>
                    `,
                    confirmButtonText: 'ENTENDIDO',
                    buttonsStyling: false,
                    customClass: {
                        confirmButton: 'premium-btn-primary'
                    }
                });
            }
        } else {
            if (res.error && res.error.includes('PROCESO_DETENIDO_POR_USUARIO')) {
                // No mostrar error si fue cancelado por el usuario, solo notificar brevemente
                Swal.fire({
                    toast: true,
                    position: 'top-end',
                    icon: 'info',
                    title: 'Proceso cancelado por el usuario',
                    showConfirmButton: false,
                    timer: 3000
                });
            } else if (res.error && res.error.includes('MES DETECTADO:')) {
                showErrorAlert('PERIODO NO PERMITIDO', cleanErrorMsg(res.error));
            } else if (res.error && res.error.includes('RUC_MISMATCH')) {
                const [_, expected, found, type] = res.error.split('|');
                showRucMismatchAlert(expected, found, type === 'folder');
            } else {
                const errMsg = res.error || 'No se pudo completar la consulta masiva';
                if (errMsg.includes('MANTENIMIENTO') || errMsg.includes('FUERA DE SERVICIO') || errMsg.includes('NO RESPONDE')) {
                    return showMaintenanceAlert(errMsg);
                }
                showErrorAlert('Error de Validación', errMsg, 'No se pudo completar la consulta masiva');
            }
        }
    } finally {
        stopTimer();
        isProcessing = false;
        updateInterfaceState();
    }
});

// HERRAMIENTA: Visor de Comprobantes
viewDocsBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true);

    try {
        isProcessing = true;
        updateInterfaceState();

        const resSelect = await window.electronAPI.selectFolder();
        if (!resSelect) return;
        const folderPath = resSelect.folderPath;
        if (!folderPath) {
            isProcessing = false;
            updateInterfaceState();
            return;
        }

        showLoadingAlert(
            'Cargando Visor...',
            'Extrayendo información detallada de los comprobantes.'
        );
        startTimer();

        const res = await window.electronAPI.getDetailedDocs({
            folderPath,
            ruc: rucInput.value
        });

        if (res.success) {
            Swal.close();
            if (res.docs.length === 0) {
                showWarningAlert('Carpeta Vacía', 'No se encontraron archivos XML válidos en la carpeta seleccionada.', 'CERRAR', '', false);
                return;
            }

            const allDocs = res.docs;
            const monthNames = ["Enero", "Febrero", "Marzo", "Abril", "Mayo", "Junio", "Julio", "Agosto", "Septiembre", "Octubre", "Noviembre", "Diciembre"];

            // Extraer opciones únicas para filtros
            const uniqueTypes = [...new Set(allDocs.map(d => d.tipo))].sort();
            const uniqueYears = [...new Set(allDocs.map(d => d.fecha.split('/')[2]))].sort((a, b) => b - a);

            // FILTRAR MESES: Solo mostrar meses que tengan documentos (BCR)
            const docMonths = [...new Set(allDocs.map(d => d.fecha.split('/')[1]))]; // Formato "01", "02", etc.
            const monthOptions = monthNames
                .map((m, i) => ({ name: m, val: String(i + 1).padStart(2, '0') }))
                .filter(m => docMonths.includes(m.val))
                .map(m => `<option value="${m.val}">${m.name.toUpperCase()}</option>`)
                .join('');

            const typeOptions = uniqueTypes.map(t => `<option value="${t}">${t.toUpperCase()}</option>`).join('');
            const yearOptions = uniqueYears.map(y => `<option value="${y}">${y}</option>`).join('');

            // Función generadora de filas (BCR)
            const getRowsHtml = (docs) => {
                if (docs.length === 0) {
                    return `<tr><td colspan="5" class="py-20 text-center text-slate-400 font-bold uppercase tracking-widest text-xs">No hay documentos con este filtro</td></tr>`;
                }
                return docs.map(d => `
                    <tr class="hover:bg-pink-50/30 transition-colors border-b border-slate-100">
                        <td class="py-3 px-4 text-[10px] font-bold text-slate-500 line-height-none">${d.fecha}</td>
                        <td class="py-3 px-4">
                            <div class="flex flex-col text-left w-[300px]">
                                <span class="text-[10px] font-black text-slate-700 leading-tight block uppercase" title="${d.emisor.toUpperCase()}">${d.emisor.toUpperCase()}</span>
                                <span class="text-[8px] text-slate-400 font-bold leading-tight mt-1">${d.ruc}</span>
                            </div>
                        </td>
                        <td class="py-3 px-4 text-[10px] font-mono font-bold text-indigo-500">${d.secuencial}</td>
                        <td class="py-3 px-4 text-right">
                            <span class="text-[11px] font-black text-slate-800">$${parseFloat(d.total).toFixed(2)}</span>
                        </td>
                        <td class="py-3 px-4 text-center">
                            <div class="flex items-center justify-center gap-2">
                                <button onclick="window.electronAPI.openFile('${d.xmlPath.replace(/\\/g, '\\\\')}')" class="w-7 h-7 bg-indigo-50 text-indigo-600 rounded-lg hover:bg-indigo-600 hover:text-white transition-all flex items-center justify-center shadow-sm group" title="Ver XML">
                                    <span class="material-symbols-outlined text-sm">code</span>
                                </button>
                                ${d.pdfPath ? `
                                    <button onclick="window.electronAPI.openFile('${d.pdfPath.replace(/\\/g, '\\\\')}')" class="w-7 h-7 bg-pink-50 text-pink-600 rounded-lg hover:bg-pink-600 hover:text-white transition-all flex items-center justify-center shadow-sm" title="Ver PDF">
                                        <span class="material-symbols-outlined text-sm">picture_as_pdf</span>
                                    </button>
                                ` : ''}
                            </div>
                        </td>
                    </tr>
                `).join('');
            };

            Swal.fire({
                title: '',
                width: '1000px',
                padding: '0',
                background: '#fff',
                showConfirmButton: true,
                confirmButtonText: 'CERRAR',
                buttonsStyling: false,
                allowOutsideClick: false,
                customClass: {
                    confirmButton: 'premium-btn-danger-outline w-[300px] mb-8'
                },
                didOpen: () => {
                    const fType = document.getElementById('vFilterType');
                    const fMonth = document.getElementById('vFilterMonth');
                    const fYear = document.getElementById('vFilterYear');
                    const vSearch = document.getElementById('vSearchEmisor');
                    const vClear = document.getElementById('vClearSearch');
                    const vReset = document.getElementById('vResetFilters');
                    const vBody = document.getElementById('vTableBody');
                    const vCount = document.getElementById('vDocCount');

                    // Función para refrescar el dropdown de meses según el año (BCR)
                    const updateMonthDropdown = () => {
                        const yearVal = fYear.value;
                        const prevMonth = fMonth.value;

                        // Filtrar meses disponibles solo para el año seleccionado
                        const availableMonths = [...new Set(
                            allDocs
                                .filter(d => yearVal === 'ALL' || d.fecha.split('/')[2] === yearVal)
                                .map(d => d.fecha.split('/')[1])
                        )];

                        let html = '<option value="ALL">TODOS LOS MESES</option>';
                        monthNames.forEach((m, i) => {
                            const val = String(i + 1).padStart(2, '0');
                            if (availableMonths.includes(val)) {
                                html += `<option value="${val}" ${val === prevMonth ? 'selected' : ''}>${m.toUpperCase()}</option>`;
                            }
                        });
                        fMonth.innerHTML = html;
                    };

                    const applyFilters = () => {
                        const typeVal = fType.value;
                        const monthVal = fMonth.value;
                        const yearVal = fYear.value;
                        const searchVal = vSearch.value.toLowerCase().trim();

                        // Mostrar/ocultar botón X del buscador
                        vClear.classList.toggle('hidden', searchVal === '');

                        const filtered = allDocs.filter(d => {
                            const [day, month, year] = d.fecha.split('/');
                            const matchType = typeVal === 'ALL' || d.tipo === typeVal;
                            const matchMonth = monthVal === 'ALL' || month === monthVal;
                            const matchYear = yearVal === 'ALL' || year === yearVal;

                            const matchSearch = searchVal === '' ||
                                d.emisor.toLowerCase().includes(searchVal) ||
                                d.ruc.includes(searchVal);

                            return matchType && matchMonth && matchYear && matchSearch;
                        });

                        vBody.innerHTML = getRowsHtml(filtered);
                        vCount.innerText = `${filtered.length} DOCUMENTOS FILTRADOS`;
                    };

                    fType.addEventListener('change', applyFilters);
                    fMonth.addEventListener('change', applyFilters);
                    fYear.addEventListener('change', () => {
                        updateMonthDropdown();
                        applyFilters();
                    });

                    vSearch.addEventListener('input', applyFilters);
                    vClear.addEventListener('click', () => {
                        vSearch.value = '';
                        applyFilters();
                        vSearch.focus();
                    });

                    vReset.addEventListener('click', () => {
                        fType.value = 'ALL';
                        fYear.value = 'ALL';
                        updateMonthDropdown();
                        fMonth.value = 'ALL';
                        vSearch.value = '';
                        applyFilters();
                    });

                    // Inicialización
                    updateMonthDropdown();
                },
                html: `
                    <div class="flex flex-col h-[750px] overflow-hidden rounded-2xl">
                        <!-- Header Visor -->
                        <div style="background: #6d28d9;" class="p-8 text-white relative">
                            <div class="flex justify-between items-center relative z-10 text-left">
                                <div class="flex items-center gap-4">
                                    <div class="w-12 h-12 bg-white/20 rounded-2xl backdrop-blur-md flex items-center justify-center">
                                        <span class="material-symbols-outlined text-3xl">grid_view</span>
                                    </div>
                                    <div>
                                        <h2 class="text-xl font-black uppercase tracking-tighter leading-none">Visor de Comprobantes</h2>
                                        <p id="vDocCount" class="text-[10px] font-bold text-white/70 uppercase tracking-widest mt-1">${allDocs.length} documentos encontrados</p>
                                    </div>
                                </div>
                                <div class="text-right">
                                    <p class="text-[9px] font-black text-white/60 uppercase tracking-widest mb-1">RUC Consultante</p>
                                    <p class="text-sm font-mono font-bold">${rucInput.value}</p>
                                    <div class="mt-3">
                                        <p class="text-[9px] font-black text-white/60 uppercase tracking-widest mb-1">Carpeta Origen</p>
                                        <p class="text-[11px] font-black text-white truncate max-w-[200px] leading-tight">${folderPath.split(/[\\/]/).pop()}</p>
                                    </div>
                                </div>
                            </div>
                        </div>

                        <!-- Filter Bar -->
                        <div class="bg-slate-50 border-b border-slate-100 px-8 py-4 flex flex-wrap gap-4 items-center justify-between">
                            <div class="flex flex-wrap gap-4 items-end">
                                <div class="flex flex-col">
                                    <label class="text-[8px] font-black text-slate-400 uppercase mb-1">Tipo Documento</label>
                                    <select id="vFilterType" class="premium-select-saas !h-8 !text-[10px] !py-0 w-36 !rounded-xl">
                                        <option value="ALL">TODOS LOS TIPOS</option>
                                        ${typeOptions}
                                    </select>
                                </div>
                                <div class="flex flex-col">
                                    <label class="text-[8px] font-black text-slate-400 uppercase mb-1">Mes</label>
                                    <select id="vFilterMonth" class="premium-select-saas !h-8 !text-[10px] !py-0 w-36 !rounded-xl">
                                        <option value="ALL">TODOS LOS MESES</option>
                                        ${monthOptions}
                                    </select>
                                </div>
                                <div class="flex flex-col">
                                    <label class="text-[8px] font-black text-slate-400 uppercase mb-1">Año</label>
                                    <select id="vFilterYear" class="premium-select-saas !h-8 !text-[10px] !py-0 w-24 !rounded-xl">
                                        <option value="ALL">TODOS</option>
                                        ${yearOptions}
                                    </select>
                                </div>
                                <div class="flex flex-col relative group">
                                    <label class="text-[8px] font-black text-slate-400 uppercase mb-1">Buscar Emisor / RUC</label>
                                    <div class="relative">
                                        <input id="vSearchEmisor" type="text" placeholder="Ej: ATIMASA..." class="!h-8 !text-[10px] pl-8 pr-8 !rounded-xl border-slate-200 focus:border-indigo-500 bg-white shadow-sm w-80 font-bold text-slate-700 outline-none border transition-all">
                                        <span class="material-symbols-outlined absolute left-2.5 top-1/2 -translate-y-1/2 text-[14px] text-slate-400">search</span>
                                        <button id="vClearSearch" class="absolute right-2 top-1/2 -translate-y-1/2 w-5 h-5 flex items-center justify-center text-slate-400 hover:text-indigo-600 hover:bg-indigo-50 rounded-full transition-all hidden">
                                            <span class="material-symbols-outlined text-[14px]">close</span>
                                        </button>
                                    </div>
                                </div>
                                <button id="vResetFilters" title="Limpiar Todo" class="w-10 h-8 flex items-center justify-center text-slate-400 hover:text-rose-600 hover:bg-rose-50 rounded-xl transition-all border border-slate-200 hover:border-rose-200 shadow-sm">
                                    <span class="material-symbols-outlined text-[20px]">delete_sweep</span>
                                </button>
                            </div>
                        </div>

                        <!-- Table Container -->
                        <div class="flex-grow overflow-auto style-scrollbar">
                            <table class="w-full text-left border-collapse">
                                <thead class="sticky top-0 bg-white z-20 shadow-sm shadow-slate-100">
                                    <tr class="bg-slate-50/80 backdrop-blur-md border-b border-slate-200">
                                        <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest">Emisión</th>
                                        <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest">Emisor / RUC</th>
                                        <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest">Secuencial</th>
                                        <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-right">Total</th>
                                        <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-center">Acciones</th>
                                    </tr>
                                </thead>
                                <tbody id="vTableBody" class="bg-white">
                                    ${getRowsHtml(allDocs)}
                                </tbody>
                            </table>
                        </div>
   
                    </div>
                `
            });

        } else {
            Swal.close();
            if (res.error && res.error.includes('RUC_MISMATCH')) {
                const [_, expected, found, type] = res.error.split('|');
                showRucMismatchAlert(expected, found, type === 'folder');
            } else {
                showErrorAlert('Error en Visor', res.error || 'No se pudo cargar la información del visor.');
            }
        }
    } finally {
        stopTimer();
        isProcessing = false;
        updateInterfaceState();
    }
});



// El Auditor ATS ha sido removido según solicitud

// HERRAMIENTA: Resumen 104 (Compras)
if (btn104) {
    // --- BOTÓN GENERAR BORRADOR 104 ---
    btn104.addEventListener('click', async () => {
        if (!isRucValid() || isProcessing) return;

        resetApp(true); // Limpiar pantalla antes de nueva acción

        try {
            isProcessing = true;
            updateInterfaceState();
            const selectResult = await window.electronAPI.selectFolder();
            if (!selectResult) {
                isProcessing = false;
                updateInterfaceState();
                return;
            }
            const folderPath = selectResult.folderPath;

            // [Sarah 104] BLOQUEO ESTRICTO DE IDENTIDAD (Image 2 logic)
            if (selectResult.detectedRuc && selectResult.detectedRuc !== rucInput.value.trim()) {
                await showRucMismatchAlert(rucInput.value.trim(), selectResult.detectedRuc, true);
                isProcessing = false;
                updateInterfaceState();
                return;
            }

            const ruc = rucInput.value.trim();
            let periodFilter = null;

            // SARAH 104: Selector de Periodo Inteligente
            try {
                showLoadingAlert('Escaneando...', 'Analizando la estructura de carpetas y periodos...');
                const pRes = await window.electronAPI.scan104Periods({
                    folderPath,
                    ruc: rucInput.value
                });

                if (pRes.success && pRes.periods.length > 0) {
                    const months = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
                    const grouped = {};

                    pRes.periods.forEach(p => {
                        const parts = p.split('_');
                        const y = parts[0];
                        const suffix = parts[1];
                        const monthList = parts[2]; // Lista de iniciales (ENE,FEB...)

                        const realVal = monthList ? `${y}_${suffix}` : p;

                        if (!grouped[y]) grouped[y] = [];

                        let label = '';
                        if (suffix === 'FULL') {
                            label = `${y} / ACUMULADO ANUAL`;
                        } else if (suffix === 'S1') {
                            label = `1 Enero - Junio / ${y}`;
                        } else if (suffix === 'S2') {
                            label = `2 Julio - Diciembre / ${y}`;
                        } else {
                            label = `${y} / ${suffix}`;
                        }
                        grouped[y].push({ val: realVal, label });
                    });

                    // Ordenar años descendente
                    const sortedYears = Object.keys(grouped).sort((a, b) => b - a);
                    let optionsHtml = '';

                    sortedYears.forEach(y => {
                        // Ordenar opciones del año: Meses (desc) > Semestres > Anual
                        grouped[y].sort((a, b) => {
                            const sA = a.val.split('_')[1];
                            const sB = b.val.split('_')[1];
                            const isMonth = (s) => !isNaN(s);

                            if (isMonth(sA) && isMonth(sB)) return parseInt(sB) - parseInt(sA);
                            if (isMonth(sA)) return -1;
                            if (isMonth(sB)) return 1;

                            const orderMap = { 'S1': 1, 'S2': 2, 'FULL': 3 };
                            return (orderMap[sA] || 4) - (orderMap[sB] || 4);
                        });

                        grouped[y].forEach(opt => {
                            optionsHtml += `<option value="${opt.val}" style="background: white; color: #334155; font-weight: 600;">${opt.label}</option>`;
                        });
                    });

                    const { value: selected } = await Swal.fire({
                        padding: '35px',
                        background: '#fff',
                        width: '450px',
                        allowOutsideClick: false,
                        showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
                        title: '',
                        html: `
                            <div style="font-family: 'Inter', sans-serif;">
                                <span class="material-symbols-outlined" style="font-size: 56px; color: #9055FD; margin-bottom: 15px;">calendar_month</span>
                                <h2 style="font-size: 1.3rem; font-weight: 800; color: #1E293B; text-transform: uppercase;">Selecciona el Periodo</h2>
                                <p style="font-size: 0.85rem; color: #64748B; margin-bottom: 25px;">El Resumen 104 se filtrará por el tiempo elegido</p>
                                
                                <div class="custom-select-wrapper">
                                    <select id="period-selector-saas" class="premium-select-saas" style="width: 100%; height: 55px; font-weight: 700; border: 2px solid #F1F5F9; border-radius: 12px; padding: 0 15px; color: #334155; font-size: 1rem; cursor: pointer; appearance: none; background: #F8FAFC; background-image: url('data:image/svg+xml;charset=US-ASCII,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20width%3D%2224%22%20height%3D%2224%22%20viewBox%3D%220%200%2024%2024%22%20fill%3D%22none%22%20stroke%3D%22%239055FD%22%20stroke-width%3D%223%22%20stroke-linecap%3D%22round%22%20stroke-linejoin%3D%22round%22%3E%3Cpolyline%20points%3D%226%209%2012%2015%2018%209%22%3E%3C%2Fpolyline%3E%3C%2Fsvg%3E'); background-repeat: no-repeat; background-position: right 15px center; background-size: 18px; outline: none; transition: border-color 0.3s;">
                                        ${optionsHtml}
                                    </select>
                                </div>
                            </div>
                        `,
                        showCancelButton: true,
                        buttonsStyling: false,
                        confirmButtonText: 'GENERAR REPORTE',
                        cancelButtonText: 'CANCELAR',
                        customClass: {
                            confirmButton: 'premium-btn-primary w-full h-[55px] rounded-xl mt-6 font-bold uppercase tracking-widest text-[11px]',
                            cancelButton: 'premium-btn-danger-outline w-full h-[55px] rounded-xl mt-2 font-bold uppercase tracking-widest',
                            actions: 'swal2-actions-column'
                        },
                        preConfirm: () => {
                            return document.getElementById('period-selector-saas').value;
                        }
                    });

                    if (!selected) {
                        isProcessing = false;
                        updateInterfaceState();
                        return;
                    }
                    periodFilter = selected;
                    startTimer(); // Iniciar ahora que el usuario confirmó
                }
            } catch (e) {
                console.error('Error UI picking period:', e);
            }

            showLoadingAlert(
                'Analizando Compras...',
                `Calculando totales para ${periodFilter === 'TODO' || !periodFilter ? 'todo el historial' : periodFilter}...`,
                'Procesando metadatos de XMLs'
            );

            const res = await window.electronAPI.generate104Report({
                folderPath,
                ruc,
                periodFilter
            });

            if (res.success) {
                const data = res.result;

                // --- VALIDACIÓN PREVENTIVA DE SEGURIDAD ---
                if (data.totalDocs === 0) {
                    if (data.omittedRuc > 0) {
                        showRucMismatchAlert(ruc, data.foundRuc);
                    } else {
                        let periodLabel = periodFilter;
                        if (periodFilter === 'TODO') periodLabel = 'ACUMULADO';
                        else if (periodFilter && periodFilter.includes('_S')) {
                            const [y, s] = periodFilter.split('_');
                            periodLabel = `${s === 'S1' ? 'Semestre 1' : 'Semestre 2'} ${y}`;
                        } else if (periodFilter && periodFilter.includes('_FULL')) {
                            const year = periodFilter.split('_')[0];
                            periodLabel = `Anual ${year}`;
                        } else if (periodFilter && periodFilter.includes('_')) {
                            const [y, m] = periodFilter.split('_');
                            const months = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
                            periodLabel = `${months[parseInt(m) - 1]} ${y}`;
                        }

                        Swal.fire({
                            icon: 'info',
                            title: 'Sin Documentos',
                            text: `No se encontraron comprobantes para el periodo: ${periodLabel}.`,
                            confirmButtonText: 'ENTENDIDO',
                            buttonsStyling: false,
                            customClass: { confirmButton: 'premium-btn-primary' }
                        });
                    }
                    return;
                }

                renderPremiumReport(res.result, periodFilter, ruc, folderPath);
            } else {
                if (res.error && res.error.includes('RUC_MISMATCH')) {
                    const [_, expected, found, type] = res.error.split('|');
                    showRucMismatchAlert(expected, found, type === 'folder');
                } else {
                    showErrorAlert('Error en Reporte', res.error || 'No se pudo generar el resumen de compras 104.');
                }
            }
        } finally {
            isProcessing = false;
            updateInterfaceState();
            stopTimer();
        }
    });
}

/**
 * Renderiza el visor premium del reporte 104 / Semestral
 * Sarah 104 Standard: Visor unificado de alta fidelidad
 */
function renderPremiumReport(data, periodFilter, ruc, folderPath) {
    const renderComprasTable = (summary, title, colorClass = '#9055FD') => {
        if (summary.totalDocs === 0) return '';
        return `
            <div style="margin-bottom: 25px;">
                <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid ${colorClass}; padding-left: 10px;">
                    ${title} (${summary.totalDocs} DOCS)
                </p>
                <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; margin-bottom: 15px; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden;">
                    <thead>
                        <tr style="background: #312e81; color: white;">
                            <th style="padding: 10px; border: 1px solid #1e1b4b; font-size: 0.85em; font-weight: 700;">DESCRIPCIÓN</th>
                            <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: center; width: 175px; font-size: 0.85em; font-weight: 700;">V. BRUTO</th>
                            <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: center; width: 175px; font-size: 0.85em; font-weight: 700;">V. NETO</th>
                            <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: center; width: 175px; font-size: 0.85em; font-weight: 700;">IMPUESTO</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${summary.compras.filter(row => row.isTotal || (Math.abs(row.v1) + Math.abs(row.v2) + Math.abs(row.v3 || 0)) > 0).map(row => `
                            <tr style="${row.isTotal ? 'background: #fefce8; font-weight: bold; border-top: 2px solid #eab308;' : ''}">
                                <td style="padding: 10px; border: 1px solid #eee; background: ${row.isTotal ? '#fefce8' : '#fdfdfd'}; width: 35%; font-weight: ${row.isTotal ? 'bold' : '500'}; color: ${row.isTotal ? '#854d0e' : '#444'}; font-size: 0.8em;">
                                    ${row.isTotal ? '<i class="fas fa-sigma" style="margin-right: 8px;"></i>' : ''}${row.desc}
                                </td>
                                <td style="padding: 6px; border: 1px solid #eee; text-align: center;">
                                    ${row.c1 ? `
                                        <div style="display: flex; align-items: center; border: 1px solid ${row.isTotal ? '#fde047' : '#e9d5ff'}; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                            <div style="background: ${row.isTotal ? '#fef9c3' : '#f5f3ff'}; color: ${row.isTotal ? '#854d0e' : '#7118e2'}; padding: 0 4px; height: 100%; display: flex; align-items: center; font-size: 0.9em; font-weight: bold; border-right: 1px solid ${row.isTotal ? '#fde047' : '#e9d5ff'}; min-width: 28px; justify-content: center;">${row.c1}</div>
                                            <div style="flex-grow: 1; padding: 0 6px; text-align: right; color: #1e293b; font-weight: ${row.isTotal ? 'bold' : '600'}; font-size: 0.8em;">$${row.v1.toFixed(2)}</div>
                                        </div>
                                    ` : '<span style="color:#ccc">-</span>'}
                                </td>
                                <td style="padding: 6px; border: 1px solid #eee; text-align: center;">
                                    ${row.c2 ? `
                                        <div style="display: flex; align-items: center; border: 1px solid ${row.isTotal ? '#fde047' : '#e9d5ff'}; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                            <div style="background: ${row.isTotal ? '#fef9c3' : '#f5f3ff'}; color: ${row.isTotal ? '#854d0e' : '#7118e2'}; padding: 0 4px; height: 100%; display: flex; align-items: center; font-size: 0.9em; font-weight: bold; border-right: 1px solid ${row.isTotal ? '#fde047' : '#e9d5ff'}; min-width: 32px; justify-content: center;">${row.c2}</div>
                                            <div style="flex-grow: 1; padding: 0 6px; text-align: right; color: #1e293b; font-weight: ${row.isTotal ? 'bold' : '600'}; font-size: 0.8em;">$${row.v2.toFixed(2)}</div>
                                        </div>
                                    ` : '<span style="color:#ccc">-</span>'}
                                </td>
                                <td style="padding: 6px; border: 1px solid #eee; text-align: center;">
                                    ${row.c3 ? `
                                        <div style="display: flex; align-items: center; border: 1px solid ${row.isTotal ? '#fde047' : '#e9d5ff'}; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                            <div style="background: ${row.isTotal ? '#fef9c3' : '#f5f3ff'}; color: ${row.isTotal ? '#854d0e' : '#7118e2'}; padding: 0 4px; height: 100%; display: flex; align-items: center; font-size: 0.9em; font-weight: bold; border-right: 1px solid ${row.isTotal ? '#fde047' : '#e9d5ff'}; min-width: 32px; justify-content: center;">${row.c3}</div>
                                            <div style="flex-grow: 1; padding: 0 6px; text-align: right; color: #1e293b; font-weight: ${row.isTotal ? 'bold' : '600'}; font-size: 0.8em;">$${row.v3.toFixed(2)}</div>
                                        </div>
                                    ` : '<span style="color:#ccc">-</span>'}
                                </td>
                            </tr>
                        `).join('')}
                    </tbody>
                </table>
            </div>
        `;
    };

    const renderVentasTable = (summary) => {
        if (!summary || summary.totalDocs === 0) return '';

        // FIX: summary.ventas es [] por defecto (truthy), verificar length > 0 antes del fallback
        const rows = (summary.ventas && summary.ventas.length > 0) ? summary.ventas : [
            { desc: 'Ventas locales tarifa diferente de cero', c1: '401', v1: summary.cas401 || 0, c2: '411', v2: summary.cas411 || 0, c3: '421', v3: summary.cas421 || 0 },
            { desc: 'Ventas locales tarifa 5%', c1: '425', v1: summary.cas425 || 0, c2: '435', v2: summary.cas435 || 0, c3: '445', v3: summary.cas445 || 0 }
        ];

        return `
            <div style="margin-bottom: 25px;">
                <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #1e3a8a; padding-left: 10px;">
                    RESUMEN DE VENTAS Y OTRAS OPERACIONES (${summary.totalDocs} DOCS)
                </p>
                <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; margin-bottom: 15px; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden;">
                    <thead>
                        <tr style="background: #312e81; color: white;">
                            <th style="padding: 10px; border: 1px solid #1e1b4b; font-size: 0.85em; font-weight: 700;">DESCRIPCIÓN</th>
                            <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: center; width: 175px; font-size: 0.85em; font-weight: 700;">V. BRUTO</th>
                            <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: center; width: 175px; font-size: 0.85em; font-weight: 700;">V. NETO</th>
                            <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: center; width: 175px; font-size: 0.85em; font-weight: 700;">IMPUESTO</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${rows.filter(row => row.isTotal || (Math.abs(row.v1) + Math.abs(row.v2) + Math.abs(row.v3 || 0)) > 0).map(row => `
                            <tr style="${row.isTotal ? 'background: #fefce8; font-weight: bold; border-top: 2px solid #eab308;' : ''}">
                                <td style="padding: 10px; border: 1px solid #eee; background: ${row.isTotal ? '#fefce8' : '#fdfdfd'}; font-weight: ${row.isTotal ? 'bold' : '500'}; color: ${row.isTotal ? '#854d0e' : '#444'}; font-size: 0.8em;">
                                    ${row.isTotal ? '<i class="fas fa-sigma" style="margin-right: 8px;"></i>' : ''}${row.desc}
                                </td>
                                <td style="padding: 6px; border: 1px solid #eee; text-align: center;">
                                    ${row.c1 ? `
                                        <div style="display: flex; align-items: center; border: 1px solid ${row.isTotal ? '#fde047' : '#e2e8f0'}; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                            <div style="background: ${row.isTotal ? '#fef9c3' : '#eff6ff'}; color: ${row.isTotal ? '#854d0e' : '#1e40af'}; padding: 0 4px; height: 100%; display: flex; align-items: center; font-size: 0.9em; font-weight: bold; border-right: 1px solid ${row.isTotal ? '#fde047' : '#e2e8f0'}; min-width: 28px; justify-content: center;">${row.c1}</div>
                                            <div style="flex-grow: 1; padding: 0 6px; text-align: right; color: #1e293b; font-weight: ${row.isTotal ? 'bold' : '600'}; font-size: 0.8em;">$${row.v1.toFixed(2)}</div>
                                        </div>
                                    ` : '<span style="color:#ccc">-</span>'}
                                </td>
                                <td style="padding: 6px; border: 1px solid #eee; text-align: center;">
                                    ${row.c2 ? `
                                        <div style="display: flex; align-items: center; border: 1px solid ${row.isTotal ? '#fde047' : '#e2e8f0'}; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                            <div style="background: ${row.isTotal ? '#fef9c3' : '#eff6ff'}; color: ${row.isTotal ? '#854d0e' : '#1e40af'}; padding: 0 4px; height: 100%; display: flex; align-items: center; font-size: 0.9em; font-weight: bold; border-right: 1px solid ${row.isTotal ? '#fde047' : '#e2e8f0'}; min-width: 32px; justify-content: center;">${row.c2}</div>
                                            <div style="flex-grow: 1; padding: 0 6px; text-align: right; color: #1e293b; font-weight: ${row.isTotal ? 'bold' : '600'}; font-size: 0.8em;">$${row.v2.toFixed(2)}</div>
                                        </div>
                                    ` : '<span style="color:#ccc">-</span>'}
                                </td>
                                <td style="padding: 6px; border: 1px solid #eee; text-align: center;">
                                    ${row.c3 ? `
                                        <div style="display: flex; align-items: center; border: 1px solid ${row.isTotal ? '#fde047' : '#e2e8f0'}; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                            <div style="background: ${row.isTotal ? '#fef9c3' : '#eff6ff'}; color: ${row.isTotal ? '#854d0e' : '#1e40af'}; padding: 0 4px; height: 100%; display: flex; align-items: center; font-size: 0.9em; font-weight: bold; border-right: 1px solid ${row.isTotal ? '#fde047' : '#e2e8f0'}; min-width: 32px; justify-content: center;">${row.c3}</div>
                                            <div style="flex-grow: 1; padding: 0 6px; text-align: right; color: #1e293b; font-weight: ${row.isTotal ? 'bold' : '600'}; font-size: 0.8em;">$${row.v3.toFixed(2)}</div>
                                        </div>
                                    ` : '<span style="color:#ccc">-</span>'}
                                </td>
                            </tr>
                        `).join('')}
                    </tbody>
                </table>
            </div>
        `;
    };

    const getSummaryTotals = (summary) => {
        return {
            base5: summary.base5 || 0,
            base8: summary.base8 || 0,
            base15: summary.base15 || 0,
            base0: summary.base0 || 0,
            iva5: summary.iva5 || 0,
            iva8: summary.iva8 || 0,
            iva15: summary.iva15 || 0,

            ncBase5: summary.ncBase5 || 0,
            ncBase8: summary.ncBase8 || 0,
            ncBase15: summary.ncBase15 || 0,
            ncBase0: summary.ncBase0 || 0,
            ncIva5: summary.ncIva5 || 0,
            ncIva8: summary.ncIva8 || 0,
            ncIva15: summary.ncIva15 || 0,

            ncValor: summary.ncValor || 0,
            contadorFacturas: summary.contadorFacturas || 0,
            contadorNotasCredito: summary.contadorNotasCredito || 0
        };
    };

    const rucTotals = getSummaryTotals(data.rucSummary);
    const ciTotals = getSummaryTotals(data.cedulaSummary);
    const rucSalesTotals = getSummaryTotals(data.rucSalesSummary);
    const ciSalesTotals = getSummaryTotals(data.cedulaSalesSummary);

    let tableHtml = `
        ${renderVentasTable(data.salesSummary)}
        <hr style="border: 0; border-top: 1px solid #e2e8f0; margin: 25px 0;">
        <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #1e40af; padding-left: 10px;">DETALLE VENTAS POR IDENTIFICACIÓN</p>
        <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; margin-bottom: 25px; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden;">
            <thead>
                <tr style="background: #4b5563; color: white;">
                    <th style="padding: 10px; border: 1px solid #374151; width: 250px; font-size: 0.85em;">DESCRIPCIÓN</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 0%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 5%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 8%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 15%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 120px; font-size: 0.85em;">TOTAL IVA</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: 500; color: #1e293b; font-size: 0.8em; white-space: nowrap;">VENTAS CON RUC [${data.rucSalesSummary.contadorFacturas} DOCS]</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${rucSalesTotals.base0.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${rucSalesTotals.base5.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${rucSalesTotals.base8.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${rucSalesTotals.base15.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 700; background: #f8fafc; font-size: 0.85em;">$${(rucSalesTotals.iva5 + rucSalesTotals.iva8 + rucSalesTotals.iva15).toFixed(2)}</td>
                </tr>
                <tr>
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: 500; color: #1e293b; font-size: 0.8em; white-space: nowrap;">VENTAS CON CÉDULA [${ciSalesTotals.contadorFacturas} DOCS]</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${ciSalesTotals.base0.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${ciSalesTotals.base5.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${ciSalesTotals.base8.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em;">$${ciSalesTotals.base15.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 700; background: #f8fafc; font-size: 0.85em;">$${(ciSalesTotals.iva5 + ciSalesTotals.iva8 + ciSalesTotals.iva15).toFixed(2)}</td>
                </tr>
                <tr style="background: #fff5f5;">
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: bold; color: #c53030; font-size: 0.8em; white-space: nowrap;">NOTA DE CRÉDITO EMITIDAS [${data.rucSalesSummary.contadorNotasCredito + data.cedulaSalesSummary.contadorNotasCredito} DOCS]</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; font-size: 0.8em;">$${(rucSalesTotals.ncBase0 + ciSalesTotals.ncBase0).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; font-size: 0.8em;">$${(rucSalesTotals.ncBase5 + ciSalesTotals.ncBase5).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; font-size: 0.8em;">$${(rucSalesTotals.ncBase8 + ciSalesTotals.ncBase8).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; background: #fff1f1; font-size: 0.8em;">$${(rucSalesTotals.ncBase15 + ciSalesTotals.ncBase15).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 700; color: #c53030; font-size: 0.8em;">$${(rucSalesTotals.ncIva5 + rucSalesTotals.ncIva8 + rucSalesTotals.ncIva15 + ciSalesTotals.ncIva5 + ciSalesTotals.ncIva8 + ciSalesTotals.ncIva15).toFixed(2)}</td>
                </tr>
                <tr style="background: #f0fdf4; border-top: 2px solid #16a34a;">
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: 900; color: #166534; font-size: 0.8em; white-space: nowrap;">TOTAL VENTAS NETO POR TARIFA</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em;">
                        $${(rucSalesTotals.base0 + ciSalesTotals.base0 - (rucSalesTotals.ncBase0 + ciSalesTotals.ncBase0)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em;">
                        $${(rucSalesTotals.base5 + ciSalesTotals.base5 - (rucSalesTotals.ncBase5 + ciSalesTotals.ncBase5)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em;">
                        $${(rucSalesTotals.base8 + ciSalesTotals.base8 - (rucSalesTotals.ncBase8 + ciSalesTotals.ncBase8)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; background: #dcfce7; font-size: 0.8em;">
                        $${(rucSalesTotals.base15 + ciSalesTotals.base15 - (rucSalesTotals.ncBase15 + ciSalesTotals.ncBase15)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em;">
                        $${(rucSalesTotals.iva5 + rucSalesTotals.iva8 + rucSalesTotals.iva15 + ciSalesTotals.iva5 + ciSalesTotals.iva8 + ciSalesTotals.iva15
            - (rucSalesTotals.ncIva5 + rucSalesTotals.ncIva8 + rucSalesTotals.ncIva15 + ciSalesTotals.ncIva5 + ciSalesTotals.ncIva8 + ciSalesTotals.ncIva15)).toFixed(2)}
                    </td>
                </tr>
            </tbody>
        </table>
        <hr style="border: 0; border-top: 1px solid #e2e8f0; margin: 25px 0;">
        ${renderComprasTable(data.rucSummary, 'RESUMEN DE ADQUISICIONES Y PAGOS', '#9055FD')}
        
        <hr style="border: 0; border-top: 1px solid #e2e8f0; margin: 25px 0;">
        <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #8b5cf6; padding-left: 10px;">DETALLE COMPRAS POR IDENTIFICACIÓN</p>
        <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; margin-bottom: 15px; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden;">
            <thead style="position: sticky; top: 0; z-index: 10;">
                <tr style="background: #4b5563; color: white;">
                    <th style="padding: 10px; border: 1px solid #374151; width: 250px; font-size: 0.85em;">DESCRIPCIÓN</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 0%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 5%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 8%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 110px; font-size: 0.85em;">BASE 15%</th>
                    <th style="padding: 10px; border: 1px solid #374151; text-align: right; width: 120px; font-size: 0.85em;">TOTAL IVA</th>
                </tr>
            </thead>
            <tbody>
                <tr>
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: 500; color: #1e293b; font-size: 0.8em; white-space: nowrap;">ADQUISICIONES CON RUC [${data.rucSummary.contadorFacturas} DOCS]</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${rucTotals.base0.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${rucTotals.base5.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${rucTotals.base8.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${rucTotals.base15.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 700; background: #f8fafc; font-size: 0.85em; white-space: nowrap;">$${(rucTotals.iva5 + rucTotals.iva8 + rucTotals.iva15).toFixed(2)}</td>
                </tr>
                <tr>
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: 500; color: #1e293b; font-size: 0.8em; white-space: nowrap;">ADQUISICIONES CON CÉDULA [${ciTotals.contadorFacturas} DOCS]</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${ciTotals.base0.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${ciTotals.base5.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${ciTotals.base8.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-size: 0.85em; white-space: nowrap;">$${ciTotals.base15.toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 700; background: #f8fafc; font-size: 0.85em; white-space: nowrap;">$${(ciTotals.iva5 + ciTotals.iva8 + ciTotals.iva15).toFixed(2)}</td>
                </tr>
                <tr style="background: #fff5f5;">
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: bold; color: #c53030; font-size: 0.8em; white-space: nowrap;">NOTA DE CRÉDITO RECIBIDAS [${data.rucSummary.contadorNotasCredito + data.cedulaSummary.contadorNotasCredito} DOCS]</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; font-size: 0.8em; white-space: nowrap;">$${(rucTotals.ncBase0 + ciTotals.ncBase0).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; font-size: 0.8em; white-space: nowrap;">$${(rucTotals.ncBase5 + ciTotals.ncBase5).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; font-size: 0.8em; white-space: nowrap;">$${(rucTotals.ncBase8 + ciTotals.ncBase8).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; color: #c53030; background: #fff1f1; font-size: 0.8em; white-space: nowrap;">$${(rucTotals.ncBase15 + ciTotals.ncBase15).toFixed(2)}</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 700; color: #c53030; font-size: 0.8em; white-space: nowrap;">$${(rucTotals.ncIva5 + rucTotals.ncIva8 + rucTotals.ncIva15 + ciTotals.ncIva5 + ciTotals.ncIva8 + ciTotals.ncIva15).toFixed(2)}</td>
                </tr>
                <tr style="background: #f0fdf4; border-top: 2px solid #16a34a;">
                    <td style="padding: 10px; border: 1px solid #eee; font-weight: 900; color: #166534; font-size: 0.8em; white-space: nowrap;">TOTAL POR TARIFA (NETO)</td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em; white-space: nowrap;">
                        $${(rucTotals.base0 + ciTotals.base0 - (rucTotals.ncBase0 + ciTotals.ncBase0)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em; white-space: nowrap;">
                        $${(rucTotals.base5 + ciTotals.base5 - (rucTotals.ncBase5 + ciTotals.ncBase5)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em; white-space: nowrap;">
                        $${(rucTotals.base8 + ciTotals.base8 - (rucTotals.ncBase8 + ciTotals.ncBase8)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; background: #dcfce7; font-size: 0.8em; white-space: nowrap;">
                        $${(rucTotals.base15 + ciTotals.base15 - (rucTotals.ncBase15 + ciTotals.ncBase15)).toFixed(2)}
                    </td>
                    <td style="padding: 10px; border: 1px solid #eee; text-align: right; font-weight: 900; color: #166534; font-size: 0.8em; white-space: nowrap;">
                        $${(rucTotals.iva5 + rucTotals.iva8 + rucTotals.iva15 + ciTotals.iva5 + ciTotals.iva8 + ciTotals.iva15
            - (rucTotals.ncIva5 + rucTotals.ncIva8 + rucTotals.ncIva15 + ciTotals.ncIva5 + ciTotals.ncIva8 + ciTotals.ncIva15)).toFixed(2)}
                    </td>
                </tr>
            </tbody>
        </table>
        ${(() => {
            const totalRetIva = data.consolidatedSummary.retenciones.reduce((sum, r) => sum + r.valor, 0);
            // [MODIFICADO] 2026-06-11 14:45 (EC) — Corrección cálculo 601/602 (SRI F104): 601 = 429 − 529 | 602 = 529 − 429 (solo el positivo se reporta)
            // cas429 = IVA ventas neto, incl. NC emitidas      → data.salesSummary.cas429           (IvaService.formatOne)
            // cas529 = crédito tributario RUC neto, incl. 526/527 → data.rucSummary.compras[isTotal].v3 (IvaService.formatOne)
            const cas429 = data.salesSummary?.cas429 || 0;
            const cas529 = data.rucSummary?.compras?.find(r => r.isTotal)?.v3 || 0;

            // Diferencia: 429 - 529
            const diferencia = cas429 - cas529;

            // Casillero 601 (Impuesto causado): Solo si Ventas > Compras (diferencia > 0)
            const cas601 = diferencia > 0 ? diferencia : 0;

            // Casillero 602 (Crédito tributario aplicable en este período): Solo si Compras > Ventas (diferencia < 0)
            const cas602 = diferencia < 0 ? Math.abs(diferencia) : 0;
            // [MODIFICADO] - OCULTAMIENTO DINÁMICO DE CASILLEROS Y ELIMINACIÓN DE SALDO
            // ============================================================================
            // 1. A petición del usuario, se eliminó completamente el bloque de "SALDO TOTAL DISPONIBLE (A TU FAVOR)"
            //    que se encontraba más abajo en el código.
            // 2. Se modificó el código HTML (líneas de abajo) agregando condicionales `cas601 > 0` y `cas602 > 0`.
            //    De esta manera, el casillero 601 y 602 solo aparecerán impresos en el PDF si existen valores generados (mayores a cero).
            //    Si su valor es 0, la fila HTML completa no se renderiza.
            // Forzamos a que el bloque siempre se renderice para que el usuario pueda ver los casilleros 601 y 602
            // if (totalRetIva <= 0 && cas601 <= 0 && cas602 <= 0) return '';

            return `
                <hr style="border: 0; border-top: 1px solid #e2e8f0; margin: 20px 0;">
                <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #f59e0b; padding-left: 10px;">RESUMEN IMPOSITIVO (VÁLIDO SRI)</p>
                <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; box-shadow: 0 2px 4px rgba(0,0,0,0.05); border-radius: 8px; overflow: hidden; border: 1px solid #e2e8f0; margin-bottom: 20px;">
                    <thead>
                        <tr style="background: #2c3e50; color: white;">
                            <th style="padding: 8px 10px; border: 1px solid #444; font-size: 0.85em;">DESCRIPCIÓN</th>
                            <th style="padding: 8px 10px; border: 1px solid #444; text-align: center; font-size: 0.85em;">VALOR</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${cas601 > 0 ? `
                        <tr>
                            <td style="padding: 10px; border: 1px solid #eee; background: #fdfdfd; width: 70%; font-weight: 500; color: #444; font-size: 0.8em;">
                                Impuesto causado
                            </td>
                            <td style="padding: 8px; border: 1px solid #eee; text-align: center;">
                                <div style="display: flex; align-items: center; border: 1px solid #cbd5e1; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                    <div style="background: #f8fafc; color: #475569; padding: 0 8px; height: 100%; display: flex; align-items: center; font-size: 0.8em; font-weight: bold; border-right: 1px solid #cbd5e1; min-width: 45px; justify-content: center;">601</div>
                                    <div style="flex-grow: 1; padding: 0 8px; text-align: right; color: #1e293b; font-weight: 600; font-size: 0.8em;">$${cas601.toFixed(2)}</div>
                                </div>
                            </td>
                        </tr>
                        ` : ''}
                        ${cas602 > 0 ? `
                        <tr>
                            <td style="padding: 10px; border: 1px solid #eee; background: #fdfdfd; width: 70%; font-weight: 500; color: #444; font-size: 0.8em;">
                                Crédito tributario aplicable en este período
                            </td>
                            <td style="padding: 8px; border: 1px solid #eee; text-align: center;">
                                <div style="display: flex; align-items: center; border: 1px solid #cbd5e1; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                    <div style="background: #f8fafc; color: #475569; padding: 0 8px; height: 100%; display: flex; align-items: center; font-size: 0.8em; font-weight: bold; border-right: 1px solid #cbd5e1; min-width: 45px; justify-content: center;">602</div>
                                    <div style="flex-grow: 1; padding: 0 8px; text-align: right; color: #1e293b; font-weight: 600; font-size: 0.8em;">$${cas602.toFixed(2)}</div>
                                </div>
                            </td>
                        </tr>
                        ` : ''}
                        ${data.consolidatedSummary.retenciones.filter(row => row.valor > 0).map(row => `
                            <tr>
                                <td style="padding: 10px; border: 1px solid #eee; background: #fdfdfd; width: 70%; font-weight: 500; color: #444; font-size: 0.8em;">
                                    ${row.descripcion}
                                </td>
                                <td style="padding: 8px; border: 1px solid #eee; text-align: right;">
                                    <div style="padding: 0 8px; text-align: right; color: #1e293b; font-weight: 600; font-size: 0.8em;">$${row.valor.toFixed(2)}</div>
                                </td>
                            </tr>
                        `).join('')}
                        <tr style="background: #fefce8; font-weight: bold; border-top: 2px solid #eab308;">
                            <td style="padding: 10px; border: 1px solid #eee; background: #fefce8; width: 70%; font-weight: bold; color: #854d0e; font-size: 0.8em;">
                                Retenciones en la fuente de IVA que le han sido efectuadas en este período
                            </td>
                            <td style="padding: 8px; border: 1px solid #eee; text-align: center;">
                                <div style="display: flex; align-items: center; border: 1px solid #fde047; border-radius: 4px; overflow: hidden; height: 32px; background: white;">
                                    <div style="background: #fef9c3; color: #854d0e; padding: 0 8px; height: 100%; display: flex; align-items: center; font-size: 0.8em; font-weight: bold; border-right: 1px solid #fde047; min-width: 45px; justify-content: center;">609</div>
                                    <div style="flex-grow: 1; padding: 0 8px; text-align: right; color: #1e293b; font-weight: bold; font-size: 0.8em;">$${totalRetIva.toFixed(2)}</div>
                                </div>
                            </td>
                        </tr>
                    </tbody>
                </table>
            `;
        })()}

        ${(() => {
            // [MODIFICADO]: Se movió el bloque de 'RETENCIONES IMPUESTO A LA RENTA' para que aparezca después del Resumen Impositivo, de acuerdo a la petición del usuario.
            const totalRetRenta = (data.consolidatedSummary.retencionesRenta || []).find(r => r.isTotal)?.valor || 0;
            if (totalRetRenta <= 0) return '';
            return `
                <div style="height: 1px; background: #e2e8f0; margin: 40px 0 30px 0;"></div>
                <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #f59e0b; padding-left: 10px;">RETENCIONES IMPUESTO A LA RENTA</p>
                <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; box-shadow: 0 2px 4px rgba(0,0,0,0.05); border-radius: 8px; overflow: hidden; border: 1px solid #e2e8f0;">
                    <thead>
                        <tr style="background: #2c3e50; color: white;">
                            <th style="padding: 8px 10px; border: 1px solid #444; font-size: 0.85em;">DESCRIPCIÓN</th>
                            <th style="padding: 8px 10px; border: 1px solid #444; text-align: center; font-size: 0.85em;">VALOR RETENIDO</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${(data.consolidatedSummary.retencionesRenta || []).filter(row => row.isTotal || row.valor > 0).map(row => `
                            <tr style="${row.isTotal ? 'background: #fefce8; font-weight: bold; border-top: 2px solid #eab308;' : ''}">
                                <td style="padding: 10px; border: 1px solid #eee; background: ${row.isTotal ? '#fefce8' : '#fdfdfd'}; width: 70%; font-weight: ${row.isTotal ? 'bold' : '500'}; color: ${row.isTotal ? '#854d0e' : '#444'}; font-size: 0.8em;">
                                    ${row.descripcion}
                                </td>
                                <td style="padding: 8px; border: 1px solid #eee; text-align: center;">
                                    ${row.isTotal ? `
                                        <div style="padding: 0 8px; text-align: right; color: #1e293b; font-weight: bold; font-size: 0.8em;">$${row.valor.toFixed(2)}</div>
                                    ` : `
                                        <div style="padding: 0 8px; text-align: right; color: #1e293b; font-weight: 600;">$${row.valor.toFixed(2)}</div>
                                    `}
                                </td>
                            </tr>
                        `).join('')}
                    </tbody>
                </table>
            `;
        })()}



        ${(() => {
            // [MODIFICADO]: Se movió el bloque 'AGENTE DE RETENCIÓN DEL IMPUESTO AL VALOR AGREGADO' (Casilleros 721-731) hacia abajo, justo después del Saldo Total Disponible, de acuerdo a la petición del usuario.
            const rets = data.salesSummary.retenciones || [];
            const totalRetIvaEmitidas = rets.reduce((sum, r) => sum + r.valor, 0);
            if (totalRetIvaEmitidas <= 0) return '';
            return `
                <hr style="border: 0; border-top: 1px solid #e2e8f0; margin: 20px 0;">
                <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #dc2626; padding-left: 10px; background: #fff1f2; padding: 8px 10px; border-radius: 4px;">AGENTE DE RETENCIÓN DEL IMPUESTO AL VALOR AGREGADO</p>
                <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; border: 1px solid #e2e8f0; border-radius: 8px; overflow: hidden; margin-bottom: 20px;">
                    <thead>
                        <tr style="background: #1e3a8a; color: white;">
                            <th style="padding: 8px 10px; border: 1px solid #1e1b4b; font-size: 0.85em;">DESCRIPCIÓN</th>
                            <th style="padding: 8px 10px; border: 1px solid #1e1b4b; text-align: center; width: 200px; font-size: 0.75em;">FÓRMULA</th>
                            <th style="padding: 8px 10px; border: 1px solid #1e1b4b; text-align: center; width: 60px; font-size: 0.85em;">CAS.</th>
                            <th style="padding: 8px 10px; border: 1px solid #1e1b4b; text-align: right; width: 120px; font-size: 0.85em;">VALOR</th>
                        </tr>
                    </thead>
                    <tbody>
                        ${rets.map(row => {
                if (row.codigo === '---' || row.valor <= 0) return '';
                return `
                                <tr>
                                    <td style="padding: 7px 10px; border: 1px solid #eee; background: #fdfdfd; font-weight: 400; color: #444; font-size: 0.8em;">${row.descripcion}</td>
                                    <td style="padding: 7px; border: 1px solid #eee; text-align: center; color: #94a3b8; font-size: 0.72em;"></td>
                                    <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-weight: bold; color: #1e3a8a; background: #eff6ff; font-size: 0.8em;">${row.codigo}</td>
                                    <td style="padding: 7px 10px; border: 1px solid #eee; text-align: right; font-size: 0.8em; color: ${row.valor > 0 ? '#1e293b' : '#cbd5e1'};">${row.valor > 0 ? '$' + row.valor.toFixed(2) : '-'}</td>
                                </tr>
                            `;
            }).join('')}
                        <tr style="background: #f0fdf4; font-weight: bold; border-top: 2px solid #16a34a;">
                            <td style="padding: 8px 10px; border: 1px solid #eee; font-weight: bold; color: #166534; font-size: 0.8em;">TOTAL IMPUESTO RETENIDO</td>
                            <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-size: 0.68em; color: #64748b;">721+723+725+727+729+731</td>
                            <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-weight: bold; color: #854d0e; background: #fef9c3; font-size: 0.8em;">799</td>
                            <td style="padding: 7px 10px; border: 1px solid #eee; text-align: right; font-weight: bold; color: #166534; font-size: 0.8em;">$${totalRetIvaEmitidas.toFixed(2)}</td>
                        </tr>
                        ${(() => {
                    // ============================================================================
                    // [MODIFICADO] - OCULTAMIENTO DINÁMICO DEL CASILLERO 800
                    // ============================================================================
                    // A petición del usuario, el casillero 800 solo debe mostrarse si tiene un valor generado.
                    // Actualmente Cirotax no calcula compensaciones automáticas para el casillero 800, por lo que su valor es 0.
                    // Si en el futuro se implementa un valor para el casillero 800, automáticamente aparecerá en el PDF.
                    const cas800 = 0;

                    if (cas800 > 0) {
                        return `
                                <tr>
                                    <td style="padding: 7px 10px; border: 1px solid #eee; background: #fdfdfd; font-size: 0.78em; color: #444;">Devolución provisional de IVA mediante compensación con retenciones efectuadas</td>
                                    <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-size: 0.72em; color: #94a3b8;"></td>
                                    <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-weight: bold; color: #1e3a8a; background: #eff6ff; font-size: 0.8em;">800</td>
                                    <td style="padding: 7px 10px; border: 1px solid #eee; text-align: right; font-size: 0.8em; color: #1e293b;">$${cas800.toFixed(2)}</td>
                                </tr>
                                `;
                    }
                    return '';
                })()}
                        <tr style="background: #fff7ed; font-weight: bold; border-top: 2px solid #ea580c;">
                            <td style="padding: 8px 10px; border: 1px solid #eee; font-weight: bold; color: #9a3412; font-size: 0.8em;">TOTAL IMPUESTO A PAGAR POR RETENCI&Oacute;N</td>
                            <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-size: 0.68em; color: #64748b;">799-800</td>
                            <td style="padding: 7px; border: 1px solid #eee; text-align: center; font-weight: bold; color: #9a3412; background: #fed7aa; font-size: 0.8em;">801</td>
                            <td style="padding: 7px 10px; border: 1px solid #eee; text-align: right; font-weight: bold; color: #9a3412; font-size: 0.8em;">$${totalRetIvaEmitidas.toFixed(2)}</td>
                        </tr>
                    </tbody>
                </table>
            `;
        })()}

        <hr style="border: 0; border-top: 1px solid #e2e8f0; margin: 25px 0;">
        <p style="text-align: left; font-weight: bold; color: #1e293b; margin-bottom: 12px; font-size: 0.85em; border-left: 4px solid #6366f1; padding-left: 10px;">DETALLE DE DOCUMENTOS PROCESADOS (SRI)</p>
        <table style="width:100%; border-collapse: collapse; text-align: left; font-size: 0.85em; box-shadow: 0 2px 4px rgba(0,0,0,0.05); border-radius: 8px; overflow: hidden; border: 1px solid #e2e8f0;">
            <thead>
                <tr style="background: #312e81; color: white;">
                    <th style="padding: 10px; border: 1px solid #1e1b4b; font-size: 0.85em;">TIPO DE DOCUMENTO / EMISIÓN</th>
                    <th style="padding: 10px; border: 1px solid #1e1b4b; text-align: right; font-size: 0.85em;">CANTIDAD</th>
                </tr>
            </thead>
            <tbody>
                ${(data.salesSummary.contadorFacturas + data.salesSummary.contadorNotasCredito + data.salesSummary.contadorComprobantesRetencion) > 0 ? `
                <tr style="background: #f8fafc; border-bottom: 2px solid #e2e8f0;">
                    <td colspan="2" style="padding: 6px 12px; font-size: 0.75em; font-weight: bold; color: #4338ca; letter-spacing: 0.05em; text-transform: uppercase;">A. DOCUMENTOS EMITIDOS (TUS VENTAS)</td>
                </tr>
                ${data.salesSummary.contadorFacturas > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">FACTURAS EMITIDAS</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.salesSummary.contadorFacturas}</td>
                </tr>` : ''}
                ${data.salesSummary.contadorNotasCredito > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">NOTAS DE CRÉDITO EMITIDAS</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.salesSummary.contadorNotasCredito}</td>
                </tr>` : ''}
                ${data.salesSummary.contadorComprobantesRetencion > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">RETENCIONES EMITIDAS</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.salesSummary.contadorComprobantesRetencion}</td>
                </tr>` : ''}
                ` : ''}

                ${(data.consolidatedSummary.contadorFacturas + data.consolidatedSummary.contadorLiquidacionCompra + data.consolidatedSummary.contadorNotasCredito + data.consolidatedSummary.contadorComprobantesRetencion) > 0 ? `
                <tr style="background: #f8fafc; border-top: 1px solid #e2e8f0; border-bottom: 2px solid #e2e8f0;">
                    <td colspan="2" style="padding: 6px 12px; font-size: 0.75em; font-weight: bold; color: #4338ca; letter-spacing: 0.05em; text-transform: uppercase;">B. DOCUMENTOS RECIBIDOS (SUS COMPRAS)</td>
                </tr>
                ${data.consolidatedSummary.contadorFacturas > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">FACTURAS RECIBIDAS</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.consolidatedSummary.contadorFacturas}</td>
                </tr>` : ''}
                ${data.consolidatedSummary.contadorLiquidacionCompra > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">LIQUIDACIONES DE COMPRA</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.consolidatedSummary.contadorLiquidacionCompra}</td>
                </tr>` : ''}
                ${data.consolidatedSummary.contadorNotasCredito > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">NOTAS DE CRÉDITO RECIBIDAS</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.consolidatedSummary.contadorNotasCredito}</td>
                </tr>` : ''}
                ${data.consolidatedSummary.contadorComprobantesRetencion > 0 ? `
                <tr style="color: #64748b;">
                    <td style="padding: 6px 12px; font-size: 0.9em; font-weight: 500;">RETENCIONES RECIBIDAS</td>
                    <td style="padding: 6px 12px; text-align: right; font-size: 0.95em; color: #1e293b; font-weight: 600;">${data.consolidatedSummary.contadorComprobantesRetencion}</td>
                </tr>` : ''}
                ` : ''}

                <tr style="background: #eff6ff; font-weight: bold; border-top: 2px solid #2563eb;">
                    <td style="padding: 10px 12px; color: #1e3a8a; font-size: 0.8em;">TOTAL DOCUMENTOS PROCESADOS</td>
                    <td style="padding: 10px 12px; text-align: right; color: #1e3a8a; font-size: 0.8em; font-weight: 900;">${data.totalDocs}</td>
                </tr>
                ${data.omittedRuc > 0 ? `
                <tr style="background: #fff5f5; color: #c53030;">
                    <td style="padding: 10px; font-weight: bold;">DOCUMENTOS OMITIDOS (OTRO RUC)</td>
                    <td style="padding: 10px; text-align: right; font-weight: bold;">${data.omittedRuc}</td>
                </tr>
                ` : ''}
            </tbody>
        </table>
        <p style="margin-top: 8px; font-size: 0.8em; color: #94a3b8; text-align: center;">* Documento referencial generado por CIROTAX.</p>
    `;

    // Título dinámico para el modal
    let modalTitle = 'BORRADOR FORMULARIO 104';
    if (periodFilter && periodFilter.includes('_S')) {
        modalTitle = 'RESUMEN SEMESTRAL IVA';
    }

    // [Sarah 104] Procesamiento de Periodo para Visualización en Encabezado
    let periodDisplay = '';
    if (periodFilter && periodFilter.includes('_')) {
        const [y, m] = periodFilter.split('_');
        if (!isNaN(m)) {
            // Caso Mes Simple: YYYY_M
            periodDisplay = `<span style="border: 2px solid #9055fd66; padding: 4px 15px; border-radius: 10px; font-weight: 800; color: #1e3a8a; background: #EEF2FF; margin-top: 10px; font-size: 1rem; box-shadow: 0 4px 6px -1px #9055fd11;">${y} / ${m}</span>`;
        } else {
            // Casos Especiales: S1, S2, FULL
            const labelMap = { 'S1': 'Semestre 1', 'S2': 'Semestre 2', 'FULL': 'Anual' };
            periodDisplay = `<span style="border: 2px solid #9055fd66; padding: 4px 15px; border-radius: 10px; font-weight: 800; color: #1e3a8a; background: #EEF2FF; margin-top: 10px; font-size: 0.9rem;">${y} / ${labelMap[m] || m}</span>`;
        }
    } else if (periodFilter === 'TODO') {
        periodDisplay = `<span style="border: 2px solid #10b98133; padding: 4px 15px; border-radius: 10px; font-weight: 800; color: #065f46; background: #ecfdf5; margin-top: 10px; font-size: 0.9rem;">ACUMULADO HISTÓRICO</span>`;
    }

    Swal.fire({
        padding: '20px',
        background: '#fff',
        width: '950px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        html: `
            <div id="report-container-104">
                <div style="text-align: center; margin-bottom: 35px; position: relative;">
                    <div style="display: flex; align-items: center; justify-content: center; gap: 15px; margin-bottom: 10px;">
                        <div style="width: 45px; height: 45px; background: #EEF2FF; border-radius: 12px; display: flex; align-items: center; justify-content: center; color: #9055FD;">
                            <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path><polyline points="14 2 14 8 20 8"></polyline><line x1="16" y1="13" x2="8" y2="13"></line><line x1="16" y1="17" x2="8" y2="17"></line><polyline points="10 9 9 9 8 9"></polyline></svg>
                        </div>
                        <h2 style="font-size: 1.8rem; font-weight: 900; color: #1e293b; margin: 0; letter-spacing: -0.025em;">${modalTitle}</h2>
                    </div>
                    <p style="font-size: 0.95rem; color: #64748b; margin: 0; font-weight: 600; text-transform: uppercase; letter-spacing: 0.05em;">Reporte referencial</p>
                    <div style="margin-top: 10px; display: flex; flex-direction: column; align-items: center; gap: 5px;">
                        <span style="font-size: 0.9rem; color: #1e40af; font-weight: 800; background: #dbeafe; padding: 2px 12px; border-radius: 6px; letter-spacing: 0.05em;">RUC: ${ruc}</span>
                        <span style="font-size: 0.85rem; color: #1e3a8a; font-weight: 700; text-transform: uppercase;">${data.consolidatedSummary.razonSocial || 'CENTRO DE INFORMACIÓN'}</span>
                        ${periodDisplay}
                    </div>
                    <div style="width: 60px; height: 4px; background: #9055FD; margin: 20px auto 0 auto; border-radius: 2px;"></div>
                </div>
                <div style="width: 100%;">
                    ${tableHtml}
                </div>
            </div>
        `,
        showConfirmButton: true,
        confirmButtonText: 'CERRAR',
        showDenyButton: true,
        denyButtonText: 'DESCARGAR PDF',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-danger-outline',
            denyButton: 'premium-btn-success-outline',
            actions: 'swal2-actions-gap'
        }
    }).then(async (swalResult) => {
        if (swalResult.isDenied) {
            const reportHtml = document.getElementById('report-container-104').innerHTML;
            const periodName = periodFilter === 'TODO' ? 'Acumulado' : (periodFilter || 'Reporte');
            const fileName = `Reporte_${periodName}_${ruc}.pdf`;

            showLoadingAlert('Generando PDF...', 'Preparando archivo para descarga...');

            const pdfRes = await window.electronAPI.saveReportPdf({
                html: reportHtml,
                filename: fileName.replace(/ /g, '_')
            });

            if (pdfRes.success) {
                Swal.fire({
                    icon: 'success',
                    title: '¡PDF Generado!',
                    html: `El reporte con <b style="color: #4F46E5; font-size: 1.1em;">${data.totalDocs}</b> comprobantes se guardó correctamente.`,
                    confirmButtonText: 'ENTENDIDO',
                    buttonsStyling: false,
                    customClass: { confirmButton: 'premium-btn-primary' }
                });
            } else if (!pdfRes.cancelled) {
                showErrorAlert('Error', 'No se pudo guardar el PDF: ' + pdfRes.error);
            }
        }
    });
}


// HERRAMIENTA: Resumen Semestral
if (btnSemestral) {
    btnSemestral.addEventListener('click', async () => {
        if (!isRucValid() || isProcessing) return;

        resetApp(true);
        try {
            isProcessing = true;
            updateInterfaceState();

            const resSelect = await window.electronAPI.selectFolder();
            if (!resSelect) {
                isProcessing = false;
                updateInterfaceState();
                return;
            }
            const folderPath = resSelect.folderPath;

            // Escaneo inteligente de periodos para Semestre
            showLoadingAlert('Escaneando...', 'Buscando años y semestres con documentos...');
            const pRes = await window.electronAPI.scan104Periods({
                folderPath,
                ruc: rucInput.value.trim()
            });

            if (!pRes.success || pRes.periods.length === 0) {
                Swal.fire({
                    icon: 'info',
                    title: 'Sin Datos',
                    text: 'No se encontraron documentos procesables en esta carpeta para generar un resumen semestral.',
                    confirmButtonText: 'ENTENDIDO',
                    buttonsStyling: false,
                    customClass: { confirmButton: 'premium-btn-primary' }
                });
                isProcessing = false;
                updateInterfaceState();
                return;
            }

            // Agrupar periodos encontrados en semestres
            const semMap = {};
            const now = getEcuadorDate();
            const currentYear = now.getFullYear();
            const currentMonth = now.getMonth() + 1;

            pRes.periods.forEach(p => {
                const parts = p.split('_');
                const year = parseInt(parts[0]);
                const suffix = parts[1];
                if (!semMap[year]) semMap[year] = new Set();

                // Evitar años futuros
                if (year > currentYear) return;

                if (suffix === 'S1' || suffix === 'S2') {
                    // Validar si el semestre ya empezó
                    if (year === currentYear && suffix === 'S2' && currentMonth < 7) return;
                    semMap[year].add(suffix);
                } else if (suffix === 'FULL') {
                    semMap[year].add('S1');
                    if (year < currentYear || currentMonth >= 7) semMap[year].add('S2');
                } else if (!isNaN(parseInt(suffix))) {
                    const month = parseInt(suffix);
                    if (month <= 6) {
                        semMap[year].add('S1');
                    } else {
                        // Solo agregar S2 si el año es pasado o si ya estamos en el segundo semestre
                        if (year < currentYear || currentMonth >= 7) {
                            semMap[year].add('S2');
                        }
                    }
                }
            });

            let optionsHtml = '';
            const sortedYears = Object.keys(semMap).sort((a, b) => b - a);

            if (sortedYears.length === 0) {
                showWarningAlert('Carpeta Vacía', 'No se detectaron documentos del 2025 o 2026 en esta ubicación.', 'CERRAR', '', false);
                isProcessing = false;
                updateInterfaceState();
                return;
            }

            sortedYears.forEach(year => {
                // Extraer periodos de este año
                const yearPeriods = pRes.periods.filter(p => p.startsWith(`${year}_`));
                const semData = {};

                yearPeriods.forEach(p => {
                    const parts = p.split('_');
                    const s = parts[1];
                    const list = parts[2];
                    if (s === 'S1' || s === 'S2') {
                        semData[s] = list;
                    }
                });

                const sortedSems = Object.keys(semData).sort();
                sortedSems.forEach(s => {
                    const label = s === 'S1' ? `1 Enero - Junio / ${year}` : `2 Julio - Diciembre / ${year}`;
                    optionsHtml += `<option value="${year}_${s}" style="background: white; color: #334155; font-weight: 600;">${label}</option>`;
                });
            });

            Swal.close(); // Cerrar loader de escaneo

            const { value: selected } = await Swal.fire({
                padding: '35px',
                background: '#fff',
                width: '450px',
                allowOutsideClick: false,
                showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
                title: '',
                html: `
                    <div style="font-family: 'Inter', sans-serif;">
                        <span class="material-symbols-outlined" style="font-size: 56px; color: #9055FD; margin-bottom: 15px;">analytics</span>
                        <h2 style="font-size: 1.3rem; font-weight: 800; color: #1E293B; text-transform: uppercase;">Resumen Semestral</h2>
                        <p style="font-size: 0.85rem; color: #64748B; margin-bottom: 25px;">Consolidado para IVA (RIMPE)</p>
                        
                        <div class="custom-select-wrapper">
                            <select id="semester-selector-saas" class="premium-select-saas" style="width: 100%; height: 55px; font-weight: 700; border: 2px solid #F1F5F9; border-radius: 12px; padding: 0 15px; color: #334155; font-size: 1rem; cursor: pointer; appearance: none; background: #F8FAFC; background-image: url('data:image/svg+xml;charset=US-ASCII,%3Csvg%20xmlns%3D%22http%3A%2F%2Fwww.w3.org%2F2000%2Fsvg%22%20width%3D%2224%22%20height%3D%2224%22%20viewBox%3D%220%200%2024%2024%22%20fill%3D%22none%22%20stroke%3D%22%239055FD%22%20stroke-width%3D%223%22%20stroke-linecap%3D%22round%22%20stroke-linejoin%3D%22round%22%3E%3Cpolyline%20points%3D%226%209%2012%2015%2018%209%22%3E%3C%2Fpolyline%3E%3C%2Fsvg%3E'); background-repeat: no-repeat; background-position: right 15px center; background-size: 18px; outline: none; transition: border-color 0.3s;">
                                ${optionsHtml}
                            </select>
                        </div>
                    </div>
                `,
                showCancelButton: true,
                buttonsStyling: false,
                confirmButtonText: 'GENERAR REPORTE',
                cancelButtonText: 'CANCELAR',
                customClass: {
                    confirmButton: 'premium-btn-primary w-full h-[55px] rounded-xl mt-6 font-bold uppercase tracking-widest text-[11px]',
                    cancelButton: 'premium-btn-danger-outline w-full h-[55px] rounded-xl mt-2 font-bold uppercase tracking-widest',
                    actions: 'swal2-actions-column'
                },
                preConfirm: () => {
                    return document.getElementById('semester-selector-saas').value;
                }
            });

            if (!selected) {
                isProcessing = false;
                updateInterfaceState();
                return;
            }

            startTimer();
            showLoadingAlert('Consolidando...', 'Analizando documentos del semestre...');

            const ruc = rucInput.value.trim();
            const res = await window.electronAPI.generate104Report({
                folderPath,
                ruc,
                periodFilter: selected
            });

            if (res.success) {
                const data = res.result;
                const periodLabel = selected.includes('_S1')
                    ? `SEMESTRE 1 ${selected.split('_')[0]}`
                    : `SEMESTRE 2 ${selected.split('_')[0]}`;

                showLoadingAlert('Generando Excel...', 'Consolidando documentos para el reporte semestral...');

                const excelRes = await window.electronAPI.generateExcelFromPaths({
                    xmlPaths: data.xmlFiles,
                    ruc: ruc,
                    periodLabel: periodLabel
                });

                if (excelRes.success) {
                    Swal.fire({
                        icon: 'success',
                        title: '¡Excel Semestral Generado!',
                        html: `Se han procesado <b style="color: #9055FD; font-size: 1.1em;">${data.totalDocs}</b> comprobantes exitosamente para este periodo.`,
                        confirmButtonText: 'ABRIR ARCHIVO',
                        showCancelButton: true,
                        cancelButtonText: 'CERRAR',
                        buttonsStyling: false,
                        customClass: {
                            actions: 'swal2-actions-row',
                            confirmButton: 'premium-btn-primary',
                            cancelButton: 'premium-btn-danger-outline'
                        }
                    }).then((r) => {
                        if (r.isConfirmed) {
                            window.electronAPI.openFile(excelRes.filePath);
                        }
                    });
                } else {
                    Swal.close(); // CERRAMOS SIEMPRE EL LOADER (Incluso si es cancelado)
                    if (!excelRes.cancelled) {
                        showErrorAlert('Error', 'No se pudo generar el archivo Excel del semestre.');
                    }
                }

            } else {
                showErrorAlert('Error', res.error || 'No se pudo procesar el reporte semestral.');
            }

        } finally {
            isProcessing = false;
            updateInterfaceState();
            stopTimer();
        }
    });
}

// Pre-cargar RUC y establecer estado inicial
document.addEventListener('DOMContentLoaded', () => {
    // --- INYECCIÓN DE ESTILOS GLOBALES (SaaS White Card) ---
    const style = document.createElement('style');
    style.innerHTML = `
        /* Premium Button: Red Outline (Cancel) */
        .premium-btn-danger-outline {
            background-color: transparent !important;
            border: 2px solid #ef4444 !important;
            color: #ef4444 !important;
            font-weight: 700 !important;
            box-shadow: none !important;
            padding: 0 24px !important;
            height: 48px !important;
            min-height: 48px !important; /* Force minimum height */
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            border-radius: 8px !important;
            font-size: 0.95rem !important;
            transition: all 0.2s ease !important;
            cursor: pointer !important;
            box-sizing: border-box !important; /* Critical for border alignment */
            min-width: 200px !important;
            flex: 0 1 auto !important;
            margin: 0 !important; /* Prevent external margins */
        }
        .premium-btn-danger-outline:hover {
            background-color: #ef4444 !important;
            color: white !important;
            transform: translateY(-1px);
        }
        .premium-btn-danger-outline:active {
            transform: translateY(0);
        }

        /* Premium Button: Primary (Confirm) */
        .premium-btn-primary {
            background-color: #9055FD !important; /* Morado Oficial */
            border: none !important;
            color: white !important;
            font-weight: 700 !important;
            box-shadow: 0 4px 6px -1px rgba(144, 85, 253, 0.3) !important;
            padding: 0 24px !important;
            height: 48px !important;
            min-height: 48px !important; /* Force minimum height */
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            border-radius: 8px !important;
            font-size: 0.95rem !important;
            transition: all 0.2s ease !important;
            cursor: pointer !important;
            box-sizing: border-box !important; /* Critical for border alignment */
            min-width: 200px !important;
            flex: 0 1 auto !important;
            margin: 0 !important; /* Prevent external margins */
        }
        .premium-btn-primary:hover {
            background-color: #7118e2 !important; /* Indigo-600 rounded */
            box-shadow: 0 6px 8px -1px rgba(144, 85, 253, 0.4) !important;
            transform: translateY(-1px);
        }
        .premium-btn-primary:active {
            transform: translateY(0);
        }

        .swal2-actions {
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            gap: 12px !important;
            width: 100% !important;
            padding: 0 20px 20px 20px !important;
        }

        /* Gap for multiple buttons */
        .swal2-actions-gap {
            gap: 15px !important;
        }

        /* Premium Button: Success Outline (PDF) */
        .premium-btn-success-outline {
            background-color: transparent !important;
            border: 2px solid #10b981 !important; /* Emerald-500 */
            color: #047857 !important; /* Emerald-700 */
            font-weight: 700 !important;
            box-shadow: none !important;
            padding: 0 24px !important;
            height: 48px !important;
            min-height: 48px !important;
            display: flex !important;
            align-items: center !important;
            justify-content: center !important;
            border-radius: 8px !important;
            font-size: 0.95rem !important;
            transition: all 0.2s ease !important;
            cursor: pointer !important;
            box-sizing: border-box !important;
            min-width: 200px !important;
            flex: 0 1 auto !important;
            margin: 0 !important;
        }
        .premium-btn-success-outline:hover {
            background-color: #10b981 !important;
            color: white !important;
            transform: translateY(-1px);
        }
        .premium-btn-success-outline:active {
            transform: translateY(0);
        }
        
        /* Spinner Animation */
        @keyframes spin { from { transform: rotate(0deg); } to { transform: rotate(360deg); } } 
        .animate-spin { animation: spin 1s linear infinite; }

        /* --- ATS MODAL STYLES (Injected for Reliability) --- */
        .ats-container { text-align: left; color: #1e293b; padding: 0; font-family: 'Inter', sans-serif; }
        .ats-header { padding: 30px 40px 10px 40px; text-align: center; }
        .ats-header-icon { 
            width: 56px; height: 56px; background: #EEF2FF; border-radius: 50%; 
            display: flex; align-items: center; justify-content: center; 
            margin: 0 auto 20px auto; color: #9055FD;
        }
        .ats-title { font-size: 1.5rem; font-weight: 800; color: #1e293b; margin-bottom: 8px; text-align: center; letter-spacing: -0.01em; }
        .ats-subtitle { font-size: 0.85rem; color: #64748B; margin-bottom: 25px; line-height: 1.5; text-align: center; padding: 0 10%; }
        .ats-body { padding: 0 40px 20px 40px; }
        .ats-grid-2 { display: grid; grid-template-columns: 1fr 1fr; gap: 20px; margin-bottom: 20px; }
        .ats-grid-3 { display: grid; grid-template-columns: 1fr 1fr 1fr; gap: 15px; margin-bottom: 5px; }
        .ats-full-row { margin-bottom: 20px; }
        .ats-label { display: block; font-size: 0.65rem; font-weight: 700; color: #94A3B8; text-transform: uppercase; margin-bottom: 8px; letter-spacing: 0.05em; padding-left: 2px; }
        .ats-input { 
            width: 100% !important; height: 48px !important; padding: 0 16px !important; 
            border: 1.5px solid #F1F5F9 !important; border-radius: 12px !important; 
            font-size: 0.95rem !important; color: #1E293B !important; font-weight: 600 !important; 
            transition: all 0.2s ease !important; background: #F8FAFC !important; box-sizing: border-box !important; 
        }
        .ats-input:focus { outline: none !important; border-color: #9055FD !important; background: white !important; box-shadow: 0 0 0 4px rgba(144, 85, 253, 0.1) !important; }
        .ats-input-razon { font-size: 0.85rem !important; height: auto !important; min-height: 54px !important; text-transform: uppercase !important; padding: 12px 16px !important; line-height: 1.4 !important; resize: none !important; }
        .ats-card-manual { background: #F8FAFC; border: 1px solid #F1F5F9; border-radius: 16px; padding: 20px; margin: 25px 0; }
        .ats-section-header { font-size: 0.65rem; font-weight: 800; color: #9055FD; text-transform: uppercase; margin-bottom: 15px; letter-spacing: 0.08em; display: flex; align-items: center; gap: 10px; }
        .ats-dropzone { 
            width: 100%; background: white; border: 2px dashed #E2E8F0; border-radius: 16px; 
            padding: 30px 20px; text-align: center; transition: all 0.3s ease; cursor: pointer; 
            display: flex; flex-direction: column; align-items: center; gap: 10px; 
        }
        .ats-dropzone:hover { border-color: #9055FD; background: #F5F3FF; }
        .ats-dropzone .material-symbols-outlined { font-size: 2.5rem !important; color: #94A3B8; transition: all 0.3s ease; }
        .ats-dropzone:hover .material-symbols-outlined { color: #9055FD; transform: translateY(-2px); }
        .ats-dropzone-text { font-size: 0.65rem; font-weight: 800; color: #64748B; text-transform: uppercase; letter-spacing: 0.05em; }
        .ats-path-display { margin-top: 10px; font-size: 0.75rem; color: #9055FD; font-weight: 700; font-family: monospace; word-break: break-all; }
        .ats-footer-actions { display: grid; grid-template-columns: 1fr 1fr; gap: 15px; padding: 0 40px 30px 40px; }
        
        /* Hide Number Input Arrows */
        input[type=number]::-webkit-inner-spin-button, 
        input[type=number]::-webkit-outer-spin-button { 
            -webkit-appearance: none; 
            margin: 0; 
        }
    `;
    document.head.appendChild(style);

    updateInterfaceState();

    // Listener Global de Progreso (Muestra X/Y en barra principal o modal)
    window.electronAPI.onDownloadProgress((data) => {
        let actionLabel = data.isLocal ? 'Analizando Local' : 'Verificando SRI';
        if (data.isPdf) actionLabel = 'Generando PDF';
        const percentage = data.total > 0 ? (data.current / data.total) * 100 : 0;

        // 1. Barra de progreso principal
        if (!progress.classList.contains('hidden')) {
            progressText.textContent = `${actionLabel}: ${data.current}/${data.total} ... ${data.clave.substring(0, 25)}`;
            const barFill = document.getElementById('progressBar');
            if (barFill) barFill.style.width = `${percentage}%`;
        }

        // 2. Modal de SweetAlert (Si existe)
        const swalProgressEl = document.getElementById('swal-progress');
        if (swalProgressEl) {
            swalProgressEl.innerHTML = `
                <div style="margin-bottom: 8px;">${actionLabel}: ${data.current} de ${data.total}</div>
                <div style="width: 100%; height: 6px; background: #E2E8F0; border-radius: 999px; overflow: hidden; margin-bottom: 8px;">
                    <div style="width: ${percentage}%; height: 100%; background: #9055FD; transition: width 0.3s ease;"></div>
                </div>
                <small style="color: #94A3B8; font-size: 0.7rem; font-family: monospace;">${data.clave.substring(0, 30)}...</small>
            `;
        }
    });
});

// --- PDF RENAMER MODULE (BCR) ---
if (renamePdfsBtn) {
    renamePdfsBtn.addEventListener('click', async () => {
        if (!isRucValid() || isProcessing) return;

        resetApp(true); // Limpiar pantalla antes de nueva acción

        try {
            isProcessing = true;
            updateInterfaceState();
            startTimer();

            const resSelect = await window.electronAPI.selectFolder();
            if (!resSelect) return;
            const folderPath = resSelect.folderPath;
            if (!folderPath) return;

            showLoadingAlert(
                'Organización Inteligente',
                'Sincronizando PDFs con metadatos XML...',
                'Renombrando archivos profesionales'
            );

            const res = await window.electronAPI.renamePdfs({
                folderPath,
                ruc: rucInput.value
            });
            Swal.close();

            if (res.success) {
                let breakdown = '';
                if (res.types && Object.keys(res.types).length > 0) {
                    const details = Object.entries(res.types)
                        .map(([tipo, qty]) => `
                            <div style="display: flex; justify-content: space-between; padding: 4px 0; border-bottom: 1px dashed #e2e8f0;">
                                <span style="font-size: 0.8rem; color: #64748b; font-weight: 600;">${tipo.toUpperCase()}:</span>
                                <b style="color: #9055FD; font-size: 0.85rem;">${qty}</b>
                            </div>
                        `).join('');

                    breakdown = `
                        <div style="margin-top: 15px; background: #fff; padding: 12px; border-radius: 12px; border: 1px solid #e2e8f0; width: 100%;">
                            ${details}
                        </div>
                    `;
                }

                Swal.close();
                const stats = res;
                let breakdownHtml = '';
                if (stats.scannedTypes && Object.keys(stats.scannedTypes).length > 0) {
                    const rows = Object.entries(stats.scannedTypes)
                        .sort((a, b) => a[0].localeCompare(b[0]))
                        .map(([label, qty]) => {
                            const icon = `<span class="material-symbols-outlined" style="font-size: 1.25rem; color: #10b981; font-weight: 800;">task_alt</span>`;
                            return `<tr style="border-bottom: 1px solid #f1f5f9;"><td style="padding: 10px 0; text-align: left;"><div style="display: flex; align-items: center; gap: 10px;">${icon}<span style="font-size: 0.8rem; color: #475569; font-weight: 600; text-transform: uppercase;">${label}</span></div></td><td style="padding: 10px 0; text-align: right;"><b style="font-size: 1rem; color: #1e293b;">${qty}</b></td></tr>`;
                        }).join('');
                    breakdownHtml = `<div style="margin-top: 15px; width: 100%; animation: slideUp 0.4s ease-out;"><p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 5px; text-align: left;">Estructura de PDFs:</p><table style="width: 100%; border-collapse: collapse;">${rows}</table></div>`;
                }
                Swal.fire({
                    width: '550px', padding: '0', background: '#fff', showConfirmButton: true, confirmButtonText: 'ENTENDIDO',
                    buttonsStyling: false, customClass: { confirmButton: 'premium-btn-primary w-[300px] mb-8' },
                    html: `
                        <div style="overflow: hidden; border-radius: 15px;">
                            <div style="background: #6d28d9; padding: 40px 20px; text-align: center;">
                                <div style="color: #fff; margin-bottom: 10px;">
                                    <span class="material-symbols-outlined" style="font-size: 4rem; font-weight: 800;">description</span>
                                </div>
                                <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; text-transform: uppercase;">ORGANIZACIÓN EXITOSA</h2>
                                <p style="color: rgba(255,255,255,0.7); margin-top: 5px; font-size: 0.8rem;">ASISTENTE DE DOCUMENTOS CIROTAX</p>
                            </div>
                            <div style="padding: 30px; color: #334155; text-align: center;">
                                <div style="background: #f8fafc; border-radius: 20px; padding: 20px; border: 1px solid #f1f5f9; margin-bottom: 20px;"><p style="margin: 0; font-size: 1rem; color: #1e293b;">Se han sincronizado <b>${stats.renamed}</b> PDFs con sus metadatos XML.</p></div>
                                <div style="display: flex; justify-content: space-around; gap: 15px; margin-bottom: 10px;">
                                    <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;"><span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">ESCANEADOS</span><b style="font-size: 1.5rem; color: #1e293b;">${stats.scanned}</b></div>
                                    <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;"><span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">RENOMBRADOS</span><b style="font-size: 1.5rem; color: #9055FD;">${stats.renamed}</b></div>
                                </div>
                                ${breakdownHtml}
                            </div>
                        </div>
                    `
                });
            } else {
                if (!checkAndHandleRucMismatch(res.error)) {
                    showErrorAlert('Error en Renombrado', res.error, 'No se pudo completar el proceso de organización');
                }
            }
        } catch (error) {
            console.error('[Renamer] Error:', error);
            if (!checkAndHandleRucMismatch(error.message)) {
                showErrorAlert('Error Fatal', 'No se pudo completar el proceso de renombrado.');
            }
        } finally {
            isProcessing = false;
            updateInterfaceState();
            stopTimer();
        }
    });
}

// --- RIDE GENERATOR MODULE ---
if (generateMissingRidesBtn) {
    generateMissingRidesBtn.addEventListener('click', async () => {
        if (!isRucValid() || isProcessing) return;

        resetApp(true);

        try {
            isProcessing = true;
            updateInterfaceState();
            startTimer();

            const resSelect = await window.electronAPI.selectFolder();
            if (!resSelect) return;
            const folderPath = resSelect.folderPath;
            if (!folderPath) {
                isProcessing = false;
                updateInterfaceState();
                return;
            }

            const waitModal = showLoadingAlert(
                'Generador RIDE',
                'Analizando XMLs y generando PDFs faltantes...',
                'Esto puede tardar unos segundos',
                true // showStopBtn
            );

            waitModal.then((result) => {
                if (result.dismiss === Swal.DismissReason.cancel) {
                    console.log('[App] 🛑 Señal de parada enviada por el usuario (RIDE Gen)');
                    window.electronAPI.stopCheckAnnulled();
                }
            });

            const res = await window.electronAPI.generateMissingRides({
                folderPath,
                ruc: rucInput.value
            });
            Swal.close();

            if (res.success) {
                const stats = res.stats || { generated: {}, skipped: {} };
                const hasGenerated = Object.keys(stats.generated || {}).length > 0;
                const hasSkipped = Object.keys(stats.skipped || {}).length > 0;

                let breakdownTableHtml = '';
                const buildRows = (obj, isNew) => {
                    return Object.entries(obj).map(([tipo, qty]) => {
                        const icon = `<span class="material-symbols-outlined" style="font-size: 1.25rem; color: #10b981; font-weight: 800;">task_alt</span>`;
                        const color = isNew ? '#9055FD' : '#64748b';
                        const label = isNew ? `${tipo} (NUEVO)` : `${tipo} (EXISTENTE)`;
                        return `
                            <tr style="border-bottom: 1px solid #f1f5f9;">
                                <td style="padding: 10px 0; text-align: left;">
                                    <div style="display: flex; align-items: center; gap: 10px;">
                                        ${icon}
                                        <span style="font-size: 0.8rem; color: #475569; font-weight: 600; text-transform: uppercase;">${label}</span>
                                    </div>
                                </td>
                                <td style="padding: 10px 0; text-align: right;">
                                    <b style="font-size: 1rem; color: ${color};">${qty}</b>
                                </td>
                            </tr>
                        `;
                    }).join('');
                };

                if (hasGenerated || hasSkipped) {
                    breakdownTableHtml = `
                        <div style="margin-top: 15px; width: 100%; animation: slideUp 0.4s ease-out;">
                            <p style="font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin-bottom: 5px; text-align: left;">Resumen de Procesamiento:</p>
                            <table style="width: 100%; border-collapse: collapse;">
                                ${buildRows(stats.generated || {}, true)}
                                ${buildRows(stats.skipped || {}, false)}
                            </table>
                        </div>
                    `;
                }

                Swal.fire({
                    width: '550px', padding: '0', background: '#fff', showConfirmButton: true, confirmButtonText: 'ENTENDIDO',
                    buttonsStyling: false, customClass: { confirmButton: 'premium-btn-primary w-[300px] mb-8' },
                    html: `
                        <div style="overflow: hidden; border-radius: 15px;">
                            <div style="background: #6d28d9; padding: 40px 20px; text-align: center;">
                                <div style="color: #fff; margin-bottom: 10px;">
                                    <span class="material-symbols-outlined" style="font-size: 4rem; font-weight: 800;">picture_as_pdf</span>
                                </div>
                                <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; text-transform: uppercase;">PROCESO COMPLETADO</h2>
                                <p style="color: rgba(255,255,255,0.7); margin-top: 5px; font-size: 0.8rem;">GENERADOR DE RIDES CIROTAX</p>
                            </div>
                            <div style="padding: 30px; color: #334155; text-align: center;">
                                <div style="background: #f8fafc; border-radius: 20px; padding: 20px; border: 1px solid #f1f5f9; margin-bottom: 20px;">
                                    <p style="margin: 0; font-size: 1rem; color: #1e293b;">Se han analizado <b>${res.total}</b> XMLs y coordinado su representación impresa.</p>
                                </div>
                                <div style="display: flex; justify-content: space-around; gap: 15px; margin-bottom: 10px;">
                                    <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;">
                                        <span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">ESCANEADOS</span>
                                        <b style="font-size: 1.5rem; color: #1e293b;">${res.total}</b>
                                    </div>
                                    <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;">
                                        <span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">GENERADOS</span>
                                        <b style="font-size: 1.5rem; color: #9055FD;">${res.generated}</b>
                                    </div>
                                </div>
                                ${breakdownTableHtml}
                            </div>
                        </div>
                    `
                });
            }
            else {
                if (!checkAndHandleRucMismatch(res.error)) {
                    showErrorAlert('Error en Proceso', res.error || 'No se pudieron generar los PDFs.');
                }
            }
        } catch (error) {
            if (!checkAndHandleRucMismatch(error.message)) {
                showErrorAlert('Error Crítico', error.message);
            }
        } finally {
            isProcessing = false;
            updateInterfaceState();
            stopTimer();
        }
    });
}

// --- RUC LOOKUP MODULE (DETAILED) ---
if (lookupRucBtn) {
    lookupRucBtn.addEventListener('click', async () => {
        // SIEMPRE pedir confirmación o permitir cambiar el RUC a consultar
        const { value: rucPrompt } = await Swal.fire({
            title: 'CONSULTA RUC',
            input: 'text',
            html: `
                <div id="rucModalHint" style="margin-top: 15px; min-height: 20px; font-family: 'Inter', sans-serif; text-transform: uppercase; font-size: 11px; font-weight: 800; letter-spacing: 0.05em;"></div>
            `,
            inputLabel: 'Ingresa el RUC de 13 dígitos que deseas consultar',
            inputPlaceholder: '0000000000001',
            allowOutsideClick: false,
            showCancelButton: true,
            confirmButtonText: 'CONSULTAR',
            cancelButtonText: 'CANCELAR',
            buttonsStyling: false,
            customClass: {
                actions: 'swal2-actions-row',
                confirmButton: 'premium-btn-primary w-[40%] mx-2',
                cancelButton: 'premium-btn-danger-outline w-[40%] mx-2',
                input: 'font-mono text-center tracking-widest border-2 border-indigo-100 rounded-xl py-4 focus:border-indigo-500'
            },
            inputAttributes: {
                maxlength: 13,
                autocapitalize: 'off',
                autocorrect: 'off'
            },
            didOpen: () => {
                const input = Swal.getInput();
                const hintDiv = document.getElementById('rucModalHint');

                const updateHint = (val) => {
                    const len = val.length;
                    if (len === 0) {
                        hintDiv.innerHTML = '<span style="color: #94a3b8;">ESPERANDO RUC...</span>';
                    } else if (len < 13) {
                        hintDiv.innerHTML = `<span style="color: #f59e0b;">● RUC INCOMPLETO (${len}/13)</span>`;
                    } else if (len === 13 && !val.endsWith('001')) {
                        hintDiv.innerHTML = `<span style="color: #ef4444;">● DEBE TERMINAR EN 001</span>`;
                    } else {
                        hintDiv.innerHTML = `<span style="color: #00BA53;">✔ RUC VÁLIDO PARA CONSULTA</span>`;
                    }
                };

                // Validar valor inicial
                updateHint(input.value);

                input.addEventListener('input', (e) => {
                    updateHint(e.target.value);
                });
            },
            inputValidator: (value) => {
                if (!value || value.length !== 13 || !/^\d+$/.test(value)) {
                    return 'Por favor ingresa un RUC válido de 13 dígitos';
                }
                if (!value.endsWith('001')) {
                    return 'El RUC debe terminar en 001';
                }
            }
        });

        if (!rucPrompt) return; // Cancelado
        const ruc = rucPrompt;

        try {
            isProcessing = true;
            updateInterfaceState();

            showLoadingAlert(
                'Consultando SRI',
                `Recuperando ficha técnica del RUC: ${ruc}`,
                'Servicio de inteligencia tributaria activo'
            );

            const res = await window.electronAPI.lookupRucDetail(ruc);
            console.log('[RUC Lookup] Respuesta recibida:', res);
            Swal.close();

            if (!res || !res.success) {
                console.error('[RUC Lookup] Respuesta sin éxito:', res);
                const errMsg = res?.error || 'No se pudo obtener información del SRI.';
                if (errMsg.includes('MANTENIMIENTO') || errMsg.includes('FUERA DE SERVICIO')) {
                    return showMaintenanceAlert(errMsg);
                }
                return showErrorAlert('ERROR DE CONSULTA', errMsg);
            }

            // Mostrar resultados en modal premium
            showRucDetailModal(res);

        } catch (error) {
            console.error('[RUC Lookup] Error capturado:', error);
            console.error('[RUC Lookup] Stack:', error.stack);
            showErrorAlert('ERROR FATAL', 'Ocurrió un error inesperado al consultar el RUC.');
        } finally {
            isProcessing = false;
            updateInterfaceState();
        }
    });
}

/**
 * Muestra el modal detallado con la información del RUC (Rediseño Premium V2)
 */
function showRucDetailModal(data) {
    const estHtml = (data.establecimientos || []).map(e => `
        <tr style="border-bottom: 1px solid #F1F5F9; transition: background 0.2s;" onmouseover="this.style.background='#F8FAFC'" onmouseout="this.style.background='transparent'">
            <td style="padding: 16px 12px; font-family: 'JetBrains Mono', monospace; font-weight: 800; color: #9055FD; font-size: 0.85rem;">${e.numero}</td>
            <td style="padding: 16px 12px;">
                <div style="font-weight: 700; color: #1E293B; font-size: 0.8rem; text-transform: uppercase; margin-bottom: 4px;">${e.nombre}</div>
                <div style="display: flex; align-items: center; gap: 4px; color: #64748B; font-size: 0.7rem; font-weight: 500;">
                    <span class="material-symbols-outlined" style="font-size: 14px;">location_on</span>
                    ${e.direccion}
                </div>
            </td>
            <td style="padding: 16px 12px; text-align: right;">
                <span style="padding: 6px 12px; background: ${e.estado === 'ABIERTO' ? '#ECFDF5' : '#FEF2F2'}; color: ${e.estado === 'ABIERTO' ? '#10B981' : '#EF4444'}; border-radius: 10px; font-size: 0.65rem; font-weight: 900; text-transform: uppercase; letter-spacing: 0.05em; border: 1px solid ${e.estado === 'ABIERTO' ? '#D1FAE5' : '#FEE2E2'};">
                    ${e.estado}
                </span>
            </td>
        </tr>
    `).join('') || '<tr><td colspan="3" style="padding: 40px; text-align: center; color: #94A3B8; font-weight: 600; font-size: 0.85rem;">SIN ESTABLECIMIENTOS REGISTRADOS</td></tr>';

    Swal.fire({
        width: '650px',
        padding: '0',
        background: '#ffffff',
        allowOutsideClick: false,
        showConfirmButton: true,
        confirmButtonText: 'FINALIZAR CONSULTA',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-primary w-[90%] mb-10 h-12'
        },
        html: `
            <div style="text-align: left; font-family: 'Inter', sans-serif; color: #1E293B; overflow: hidden; border-radius: 20px;">
                <!-- Header Premium -->
                <div style="background: linear-gradient(135deg, #F8FAFC 0%, #EFF6FF 100%); padding: 25px; border-bottom: 1px solid #E2E8F0; position: relative;">
                    <div style="display: flex; align-items: center; gap: 18px;">
                        <div style="width: 65px; height: 65px; background: white; border-radius: 18px; display: flex; align-items: center; justify-content: center; box-shadow: 0 12px 18px -5px rgba(0,0,0,0.05); border: 1px solid #E2E8F0; color: #9055FD; flex-shrink: 0;">
                            <span class="material-symbols-outlined" style="font-size: 36px;">verified</span>
                        </div>
                        <div style="flex-grow: 1;">
                            <div style="display: flex; align-items: center; gap: 8px; margin-bottom: 5px;">
                                <span style="background: #9055FD; color: white; padding: 2px 7px; border-radius: 5px; font-size: 0.55rem; font-weight: 900; text-transform: uppercase; letter-spacing: 0.1em;">${data.tipo || 'CONTRIBUYENTE'}</span>
                                <span style="background: ${data.estado.toUpperCase().includes('ACTIVO') ? '#ECFDF5' : '#FEF2F2'}; color: ${data.estado.toUpperCase().includes('ACTIVO') ? '#10B981' : '#EF4444'}; padding: 2px 7px; border-radius: 5px; font-size: 0.55rem; font-weight: 900; text-transform: uppercase; border: 1px solid ${data.estado.toUpperCase().includes('ACTIVO') ? '#D1FAE5' : '#FEE2E2'};">
                                    ${data.estado}
                                </span>
                            </div>
                            <h2 style="font-size: 1.25rem; font-weight: 900; color: #0F172A; margin: 0; text-transform: uppercase; letter-spacing: -0.02em; line-height: 1.1;">${data.razonSocial}</h2>
                            <div style="display: flex; gap: 10px; margin-top: 6px; align-items: center;">
                                <div style="display: flex; align-items: center; gap: 4px; color: #475569; font-weight: 700; font-size: 0.9rem; font-family: 'JetBrains Mono', monospace;">
                                    <span class="material-symbols-outlined" style="font-size: 14px; color: #9055FD;">fingerprint</span>
                                    ${data.ruc}
                                </div>
                                <div style="width: 1px; height: 10px; background: #CBD5E1;"></div>
                                <div style="font-size: 0.65rem; color: #64748B; font-weight: 600;">
                                    RÉGIMEN: <span style="color: #1E293B; font-weight: 800;">${data.categoria || 'NO DEFINIDO'}</span>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Content Grid (Estilo Oficial SRI) -->
                <div style="padding: 20px 30px; max-height: 65vh; overflow-y: auto;">
                    
                    <!-- Ficha Técnica Estilo SRI (Tablas Azules) -->
                    <div style="margin-bottom: 20px;">
                        <table style="width: 100%; border-collapse: collapse; margin-bottom: 12px; border: 1px solid #E2E8F0; border-radius: 8px; overflow: hidden;">
                            <thead>
                                <tr style="background: #004595; color: white;">
                                    <th style="padding: 8px; font-size: 0.7rem; font-weight: 800; border-right: 1px solid rgba(255,255,255,0.2);">Tipo contribuyente</th>
                                    <th style="padding: 8px; font-size: 0.7rem; font-weight: 800; border-right: 1px solid rgba(255,255,255,0.2);">Clase</th>
                                    <th style="padding: 8px; font-size: 0.7rem; font-weight: 800;">Régimen</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr style="text-align: center; background: #F8FAFC;">
                                    <td style="padding: 10px; font-size: 0.8rem; color: #1E293B; font-weight: 600; border-right: 1px solid #E2E8F0;">${data.tipo.toUpperCase()}</td>
                                    <td style="padding: 10px; font-size: 0.8rem; color: #1E293B; font-weight: 600; border-right: 1px solid #E2E8F0;">${data.clase.toUpperCase()}</td>
                                    <td style="padding: 10px; font-size: 0.8rem; color: #1E293B; font-weight: 600;">${data.categoria.toUpperCase()}</td>
                                </tr>
                            </tbody>
                        </table>

                        <table style="width: 100%; border-collapse: collapse; margin-bottom: 20px; border: 1px solid #E2E8F0; border-radius: 8px; overflow: hidden;">
                            <thead>
                                <tr style="background: #004595; color: white;">
                                    <th style="padding: 8px; font-size: 0.7rem; font-weight: 800; border-right: 1px solid rgba(255,255,255,0.2);">Obligado a llevar contabilidad</th>
                                    <th style="padding: 8px; font-size: 0.7rem; font-weight: 800; border-right: 1px solid rgba(255,255,255,0.2);">Agente de retención</th>
                                    <th style="padding: 8px; font-size: 0.7rem; font-weight: 800;">Contribuyente especial</th>
                                </tr>
                            </thead>
                            <tbody>
                                <tr style="text-align: center; background: #F8FAFC;">
                                    <td style="padding: 10px; font-size: 0.8rem; color: #1E293B; font-weight: 600; border-right: 1px solid #E2E8F0;">${data.obligadoContabilidad}</td>
                                    <td style="padding: 10px; font-size: 0.8rem; color: #1E293B; font-weight: 600; border-right: 1px solid #E2E8F0;">${data.agenteRetencion || 'NO'}</td>
                                    <td style="padding: 10px; font-size: 0.8rem; color: #1E293B; font-weight: 600;">${data.contribuyenteEspecial || 'NO'}</td>
                                </tr>
                            </tbody>
                        </table>
                    </div>

                    <!-- Representante Legal (Nuevo) -->
                    ${data.representanteLegal ? `
                        <div style="background: #F8FAFC; border: 1px solid #E2E8F0; border-radius: 12px; padding: 15px; margin-bottom: 20px; display: flex; align-items: flex-start; gap: 12px;">
                            <div style="width: 40px; height: 40px; background: #9055FD; border-radius: 10px; display: flex; align-items: center; justify-content: center; color: white; flex-shrink: 0;">
                                <span class="material-symbols-outlined">person</span>
                            </div>
                            <div style="flex-grow: 1;">
                                <h3 style="font-size: 0.6rem; font-weight: 800; text-transform: uppercase; color: #94A3B8; margin-bottom: 5px;">Representante Legal</h3>
                                <div style="display: flex; flex-direction: column; gap: 3px;">
                                    <div style="font-size: 0.85rem; font-weight: 800; color: #1E293B; text-transform: uppercase;">${data.representanteLegal.nombre}</div>
                                    <div style="display: flex; align-items: center; gap: 5px; color: #64748B; font-size: 0.7rem; font-weight: 600;">
                                        <span class="material-symbols-outlined" style="font-size: 14px;">badge</span>
                                        ID: <span style="font-family: 'JetBrains Mono', monospace; font-weight: 800; color: #9055FD;">${data.representanteLegal.identificacion}</span>
                                    </div>
                                </div>
                            </div>
                        </div>
                    ` : ''}

                    <!-- Actividad Principal (Caja Oscura) -->
                    <div style="background: #1E293B; border-radius: 12px; padding: 15px; color: white; margin-bottom: 20px;">
                        <div style="display: flex; align-items: center; gap: 8px; margin-bottom: 8px; color: #94A3B8;">
                            <span class="material-symbols-outlined" style="font-size: 16px;">work</span>
                            <h3 style="font-size: 0.6rem; font-weight: 800; text-transform: uppercase; letter-spacing: 0.1em; margin: 0;">Actividad Principal</h3>
                        </div>
                        <p style="font-size: 0.75rem; line-height: 1.5; font-weight: 500; color: #E2E8F0; margin: 0;">
                            ${data.actividadEconomica}
                        </p>
                    </div>

                    <!-- Catastro de Establecimientos -->
                    <div style="background: #FFFFFF; border: 1px solid #F1F5F9; border-radius: 16px; padding: 20px; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.02);">
                        <div style="display: flex; align-items: center; justify-content: space-between; margin-bottom: 15px;">
                            <div style="display: flex; align-items: center; gap: 8px;">
                                <span class="material-symbols-outlined" style="color: #9055FD; font-size: 18px;">storefront</span>
                                <h3 style="font-size: 0.7rem; font-weight: 900; color: #1E293B; text-transform: uppercase; letter-spacing: 0.05em; margin: 0;">CATASTRO DE ESTABLECIMIENTOS (${data.establecimientos.length})</h3>
                            </div>
                            <span style="font-size: 0.55rem; color: #94A3B8; font-weight: 700; text-transform: uppercase;">REGISTROS OFICIALES SRI</span>
                        </div>
                        
                        <div style="display: grid; gap: 15px;">
                            ${estHtml || `
                                <div style="text-align: center; padding: 30px; color: #94A3B8; border: 2px dashed #F1F5F9; border-radius: 12px;">
                                    <span class="material-symbols-outlined" style="font-size: 32px; margin-bottom: 10px;">info</span>
                                    <p style="margin: 0; font-size: 0.8rem; font-weight: 600;">No se registran establecimientos adicionales</p>
                                </div>
                            `}
                        </div>
                    </div>
                </div>
                </div>
            </div>
        `
    });
}


// Módulos: Sincronizador SRI (Light Mode)
smartSyncBtn.addEventListener('click', async () => {
    if (!isRucValid() || isProcessing) return;

    resetApp(true); // Limpiar pantalla antes de nueva acción

    syncRuc.value = rucInput.value;

    // Set default month/year (Sarah 104)
    const now = new Date();
    if (syncMonth) syncMonth.value = String(now.getMonth() + 1);

    // El año ya está poblado dinámicamente, solo nos aseguramos de que apunte al actual
    if (syncYear) syncYear.value = String(now.getFullYear());

    syncModal.classList.remove('hidden');

    // Ocultar análisis previo para no confundir al usuario durante la sincronización
    if (fileInfo) fileInfo.classList.add('hidden');
    if (result) result.classList.add('hidden');

    // Cargar contraseña guardada si existe (Sarah 104)
    const savedPass = localStorage.getItem('sri_pass_tmp');
    if (savedPass) {
        syncPass.value = savedPass;
    } else {
        syncPass.value = '';
    }
});

closeSyncModalBtn.addEventListener('click', () => {
    syncModal.classList.add('hidden');
    if (syncType) syncType.value = '1';
});

toggleSyncPass.addEventListener('click', () => {
    const isPass = syncPass.type === 'password';
    syncPass.type = isPass ? 'text' : 'password';
    const icon = toggleSyncPass.querySelector('.material-symbols-outlined');
    if (icon) icon.textContent = isPass ? 'visibility_off' : 'visibility';
});

// Guardar contraseña localmente al escribir (Sarah 104)
syncPass.addEventListener('input', () => {
    localStorage.setItem('sri_pass_tmp', syncPass.value);
});

// Limpiar contraseña si se borra el RUC (Sarah 104)
syncRuc.addEventListener('input', () => {
    if (!syncRuc.value || syncRuc.value.trim() === '') {
        syncPass.value = '';
        localStorage.removeItem('sri_pass_tmp');
    }
});

async function handleSyncAction(syncMode) {
    if (isProcessing) return;
    const ruc = syncRuc.value;
    const pass = syncPass.value;
    const year = syncYear.value;
    const month = syncMonth.value;
    const type = syncType.value;
    const typeName = syncType.options[syncType.selectedIndex].text;

    if (!pass || pass.trim() === '') {
        showErrorAlert('Contraseña Requerida', 'La contraseña es obligatoria para iniciar el navegador');
        return;
    }

    const now = new Date();
    if (parseInt(year) > now.getFullYear() || (parseInt(year) === now.getFullYear() && parseInt(month) > (now.getMonth() + 1))) {
        showErrorAlert('Fecha Inválida', 'No puedes seleccionar una fecha futura');
        return;
    }

    // Cerrar modal de config
    syncModal.classList.add('hidden');

    const waitModal = Swal.fire({
        padding: '0',
        background: '#fff',
        width: '500px',
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                <div id="white-card-icon" style="width: 80px; height: 80px; background: #EEF2FF; border-radius: 20px; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; color: #9055FD; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.05);">
                    <span class="material-symbols-outlined" style="font-size: 44px; font-weight: 800;">sync</span>
                </div>
                <h2 id="white-card-title" style="font-size: 1.4rem; font-weight: 800; color: #1e293b; margin: 0 0 8px 0; text-transform: uppercase; letter-spacing: -0.01em;">Sincronizador SRI</h2>
                <div id="white-card-subtitle" style="background: #F8FAFC; color: #64748B; padding: 6px 14px; border-radius: 999px; font-size: 0.7rem; font-weight: 800; text-transform: uppercase; margin-bottom: 10px; border: 1px solid #F1F5F9; letter-spacing: 0.05em;">${typeName}</div>
                <div style="font-size: 0.85rem; color: #9055FD; font-weight: 900; margin-bottom: 25px; text-transform: uppercase; letter-spacing: 0.1em;">Periodo: ${month.toString().padStart(2, '0')}/${year} - ${syncMode}</div>
                
                <div id="premium-status-box" style="background: #F8FAFC; border: 1px solid #F1F5F9; padding: 25px; border-radius: 20px; width: 90%; text-align: center; position: relative;">
                    <div id="status-main" style="font-size: 1.15rem; font-weight: 800; color: #1e293b; margin-bottom: 8px;">Preparando asistente...</div>
                    <div id="status-sub" style="font-size: 0.85rem; color: #94A3B8; margin-bottom: 20px; font-weight: 500; min-height: 40px; display: flex; align-items: center; justify-content: center;">Configurando parámetros de conexión segura de nivel empresarial.</div>

                    
                    <div id="premium-progress-wrapper" class="hidden" style="width: 100%; height: 10px; background: #E2E8F0; border-radius: 999px; overflow: hidden; margin-bottom: 15px; box-shadow: inset 0 2px 4px rgba(0,0,0,0.05);">
                        <div id="premium-progress-fill" style="width: 0%; height: 100%; background: linear-gradient(90deg, #9055FD, #8B5CF6); transition: width 0.4s ease; position: relative;" class="shimmer"></div>
                    </div>

                    <div id="premium-timer-wrapper" class="hidden" style="display: flex; flex-direction: column; align-items: center; justify-content: center; gap: 8px; margin-top: 15px; padding-top: 15px; border-top: 1px solid #F1F5F9;">
                        <div style="display: flex; items-center; gap: 10px;">
                            <span style="font-size: 0.65rem; color: #CBD5E1; text-transform: uppercase; font-weight: 800; letter-spacing: 0.1em;">Tiempo transcurrido:</span>
                            <span id="premium-timer" style="font-family: 'Inter', sans-serif; font-size: 0.9rem; font-weight: 800; color: #9055FD; background: #EEF2FF; padding: 4px 10px; border-radius: 8px; border: 1px solid #E0E7FF;">00:00</span>
                        </div>
                        <div id="premium-reload-countdown" class="hidden" style="font-size: 0.7rem; font-weight: 900; color: #F59E0B; text-transform: uppercase; letter-spacing: 0.05em; animation: pulse 1s infinite;">
                            Re-intentando en 5s...
                        </div>
                    </div>
                </div>

                <div id="premium-action-area" style="margin-top: 25px; width: 90%;"></div>
                <button id="btnStartScrape" class="hidden"></button>
            </div>
        `,
        allowOutsideClick: false,
        buttonsStyling: false,
        showConfirmButton: false,
        showCancelButton: true,
        cancelButtonText: 'DETENER PROCESO',
        customClass: { cancelButton: 'premium-btn-danger-outline w-[90%] mb-10' },
        didOpen: () => {
            const btn = document.getElementById('btnStartScrape');
            const timerWrapper = document.getElementById('premium-timer-wrapper');
            const premiumTimer = document.getElementById('premium-timer');

            // Iniciar Timer Global Inmediato (Sarah 104)
            const startTime = Date.now();
            if (timerWrapper) timerWrapper.classList.remove('hidden');

            const timerInterval = setInterval(() => {
                const elapsed = Math.floor((Date.now() - startTime) / 1000);
                const m = Math.floor(elapsed / 60).toString().padStart(2, '0');
                const s = (elapsed % 60).toString().padStart(2, '0');
                const timeStr = `${m}:${s}`;
                if (premiumTimer) premiumTimer.textContent = timeStr;

                // Si el modal se cierra, limpiar intervalo
                if (!Swal.isVisible()) clearInterval(timerInterval);
            }, 1000);

            btn.addEventListener('click', async () => {
                btn.disabled = true;
                const scrapeRes = await window.electronAPI.scrapeSyncTable();

                if (scrapeRes.success) {
                    // ACUMULAR CLAVES DESCARGADAS PARA EL REPORTE FINAL
                    if (scrapeRes.downloadedClaves) {
                        currentDownloadedClaves = [...new Set([...currentDownloadedClaves, ...scrapeRes.downloadedClaves])];
                        console.log(`[App] Claves descargadas acumuladas: ${currentDownloadedClaves.length}`);
                    }

                    const res = scrapeRes;

                    // Si hay más tipos pendientes, actualizamos UI y esperamos al siguiente TABLE_DETECTED
                    if (res.morePending) {
                        const statusMain = document.getElementById('status-main');
                        const statusSub = document.getElementById('status-sub');
                        if (statusMain) statusMain.innerText = 'Fase Completada';
                        if (statusSub) statusSub.innerHTML = `Siguiente lote: <b style="color: #9055FD;">${res.nextType}</b>...`;

                        btn.disabled = false; // Re-habilitar por si acaso el auto-click falla
                        await loadXmlFolderAutomated(res.path);
                        return; // No mostramos popup final todavía
                    }

                    await loadXmlFolderAutomated(res.path);

                    // --- REPORTE DE FALLOS (BCR: Blindaje contra descuadres) ---
                    if (res.failedClaves && res.failedClaves.length > 0) {
                        const failedListHtml = res.failedClaves.map(f => `
                            <div style="text-align: left; padding: 10px; border-bottom: 1px solid #F1F5F9; font-family: 'JetBrains Mono', monospace; line-height: 1.2;">
                                <div style="font-size: 0.75rem; font-weight: 800; color: #EF4444; margin-bottom: 2px;">${f.clave}</div>
                                <div style="font-size: 0.65rem; color: #64748B; font-weight: 700; text-transform: uppercase;">${f.tipo} | <span style="color: #9055FD;">${f.motivo}</span></div>
                            </div>
                        `).join('');

                        await Swal.fire({
                            width: '500px',
                            background: '#fff',
                            title: '',
                            icon: 'warning',
                            html: `
                                <div style="text-align: center; padding-top: 10px;">
                                    <h2 style="font-size: 1.25rem; font-weight: 800; color: #1E293B; margin-bottom: 15px; text-transform: uppercase;">⚠️ Descargas no completadas</h2>
                                    <p style="font-size: 0.85rem; color: #64748B; margin-bottom: 20px; font-weight: 500;">
                                        Los siguientes <b>${res.failedClaves.length}</b> documentos no pudieron bajarse por bloqueos o errores del portal SRI.
                                        <span style="display: block; margin-top: 10px; color: #EF4444; font-weight: 800;">
                                            DEBERÁS DESCARGARLOS MANUALMENTE PARA EVITAR DESCUADRES.
                                        </span>
                                    </p>
                                    <div style="max-height: 250px; overflow-y: auto; border: 1px solid #E2E8F0; border-radius: 12px; background: #F8FAFC; margin-bottom: 20px;">
                                        ${failedListHtml}
                                    </div>
                                </div>
                            `,
                            confirmButtonText: 'HE TOMADO NOTA',
                            buttonsStyling: false,
                            customClass: { confirmButton: 'premium-btn-primary w-full' }
                        });
                    }

                    // Cálculo inteligente de trabajo pendiente (Sarah 104)
                    let pendingNew = 0;
                    if (lastAnalysisStats) {
                        for (const s of Object.values(lastAnalysisStats)) pendingNew += (s.new || 0);
                    }
                    const hasWorkToDo = (res.downloaded > 0) || (pendingNew > 0);

                    if ((res.isEmpty || (res.total === 0 && res.downloaded === 0)) && currentDownloadedClaves.length === 0) {
                        Swal.fire({
                            padding: '0', background: '#fff', width: '450px',
                            allowOutsideClick: false,
                            showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
                            title: '',
                            html: `
                                <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                                    <div style="width: 80px; height: 80px; background: #F1F5F9; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #E2E8F0; color: #64748B;">
                                        <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">search_off</span>
                                    </div>
                                    <h2 style="font-size: 1.4rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; text-transform: uppercase;">Sin Resultados</h2>
                                    <p style="font-size: 0.9rem; color: #94A3B8; font-weight: 600;">No se detectaron documentos en el portal</p>
                                </div>
                            `,
                            confirmButtonText: 'ENTENDIDO', buttonsStyling: false,
                            customClass: { confirmButton: 'premium-btn-primary w-[90%] mb-10' }
                        });
                    } else if (res.downloaded === 0 && !hasWorkToDo) {
                        // NADA NUEVO EN PORTAL Y NADA NUEVO POR REPORTAR EN DISCO
                        Swal.fire({
                            padding: '0', background: '#fff', width: '450px',
                            allowOutsideClick: false,
                            showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
                            title: '',
                            html: `
                                <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                                    <div style="width: 80px; height: 80px; background: #ECFDF5; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #D1FAE5; color: #059669;">
                                        <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">verified</span>
                                    </div>
                                    <h2 style="font-size: 1.4rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; text-transform: uppercase;">Portal al Día</h2>
                                    <p style="font-size: 0.9rem; color: #94A3B8; font-weight: 600; text-transform: uppercase;">Toda la información ya está procesada</p>
                                </div>
                            `,
                            confirmButtonText: 'SISTEMA AL DÍA', buttonsStyling: false,
                            customClass: { confirmButton: 'premium-btn-primary w-[90%] mb-10' }
                        });
                    } else {
                        // HAY TRABAJO (Descargamos algo o hay pendientes de antes)
                        const isSyncOnly = res.downloaded === 0;
                        Swal.fire({
                            padding: '0', background: '#fff', width: '450px',
                            allowOutsideClick: false,
                            showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
                            title: '',
                            html: `
                                <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                                    <div style="width: 80px; height: 80px; background: #F0FDF4; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #DCFCE7; color: #10B981;">
                                        <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">rocket_launch</span>
                                    </div>
                                    <h2 style="font-size: 1.4rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; text-transform: uppercase;">${isSyncOnly ? 'Sincronización Éxitosa' : 'Descarga Completada'}</h2>
                                    <p style="font-size: 0.85rem; color: #64748B; margin-bottom: 12px; font-weight: 500;">
                                        ${isSyncOnly
                                    ? `Los <b style="color: #9055FD;">${res.total}</b> documentos ya están en tu PC.`
                                    : `Se han obtenido <b style="color: #9055FD;">${res.downloaded}</b> de <b style="color: #2563EB;">${res.total}</b> documentos.`
                                }
                                    </p>
                                    <div style="display: flex; gap: 10px; margin-bottom: 15px;">
                                        <div style="display: flex; align-items: center; gap: 8px; background: #F8FAFC; padding: 10px 15px; border-radius: 12px; border: 1px solid #F1F5F9;">
                                            <span class="material-symbols-outlined" style="font-size: 18px; color: #9055FD;">article</span>
                                            <div>
                                                <p style="font-size: 0.6rem; color: #94A3B8; font-weight: 800; text-transform: uppercase; margin: 0;">Iniciando Reports...</p>
                                            </div>
                                        </div>
                                        <div style="display: flex; align-items: center; gap: 8px; background: #EEF2FF; padding: 10px 15px; border-radius: 12px; border: 1px solid #E0E7FF;">
                                            <span class="material-symbols-outlined" style="font-size: 18px; color: #6366F1;">timer</span>
                                            <div>
                                                <p style="font-size: 0.6rem; color: #6366F1; font-weight: 800; text-transform: uppercase; margin: 0;">Tiempo Total</p>
                                                <p style="font-size: 0.85rem; color: #1E293B; font-weight: 900; margin: 0;">${res.duration || '00:00'}</p>
                                            </div>
                                        </div>
                                    </div>
                                </div>
                            `,
                            timer: 4000,
                            showConfirmButton: false,
                            showConfirmButton: false,
                            didClose: () => {
                                if (processBtn && !processBtn.disabled) {
                                    console.log('[App] Auto-triggering final process (Work detected after Sync)');

                                    // Forzamos un reset del UI de fondo para que el usuario vea la limpieza
                                    if (fileInfo) fileInfo.classList.add('hidden');
                                    if (result) result.classList.add('hidden');

                                    processBtn.click();
                                } else if (res.downloaded === 0) {
                                    // Me aseguré de que diga TODO AL DÍA si no hubo descargas (Sarah 104)
                                    processBtn.innerText = 'SISTEMA AL DÍA';
                                    processBtn.style.opacity = '0.7';

                                    // Sincronizar el estado del card de procesamiento por si acaso no se triggereó el click
                                    if (initialProcessView) initialProcessView.classList.add('hidden');
                                    if (result) {
                                        result.classList.remove('hidden');
                                        const statsDocs = document.getElementById('statsDocs');
                                        if (statsDocs) {
                                            statsDocs.textContent = 'AL DÍA';
                                            statsDocs.style.color = '#10B981';
                                        }
                                        const statsTime = document.getElementById('statsTime');
                                        if (statsTime) statsTime.textContent = res.duration || '0.0s';
                                    }
                                }
                            }
                        });
                    }
                } else {
                    btn.disabled = false;
                    showErrorAlert('Error de Sincronización', scrapeRes.error || 'No se pudo completar la descarga desde el SRI.');
                }
            });
        }
    });

    waitModal.then((result) => {
        if (result.isDismissed) window.electronAPI.stopSmartSync();
    });

    const startRes = await window.electronAPI.startSmartSync({ ruc, user: ruc, pass, year, month, type, mode: syncMode });
    if (!startRes.success) {
        Swal.close();
        showErrorAlert('Error Crítico', startRes.error || 'No se pudo iniciar el motor de automatización.');
    } else {
        Swal.close();
        const stats = startRes;
        Swal.fire({
            width: '550px', padding: '0', background: '#fff', showConfirmButton: true, confirmButtonText: 'ENTENDIDO',
            buttonsStyling: false, customClass: { confirmButton: 'premium-btn-primary w-[300px] mb-8' },
            html: `
                <div style="overflow: hidden; border-radius: 15px;">
                    <div style="background: #10B981; padding: 40px 20px; text-align: center;">
                        <div style="color: #fff; margin-bottom: 10px;">
                            <span class="material-symbols-outlined" style="font-size: 4rem; font-weight: 800;">cloud_download</span>
                        </div>
                        <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; text-transform: uppercase;">DESCARGA COMPLETADA</h2>
                        <p style="color: rgba(255,255,255,0.7); margin-top: 5px; font-size: 0.8rem;">GESTIÓN SRI CIROTAX</p>
                    </div>
                    <div style="padding: 30px; color: #334155; text-align: center;">
                        <div style="background: #f8fafc; border-radius: 20px; padding: 20px; border: 1px solid #f1f5f9; margin-bottom: 20px;">
                            <p style="margin: 0; font-size: 1rem; color: #1e293b;">Se han descargado <b>${stats.downloaded}</b> comprobantes con éxito.</p>
                        </div>
                        <div style="display: flex; justify-content: space-around; gap: 15px; margin-bottom: 10px;">
                            <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;">
                                <span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">ENCONTRADOS</span>
                                <b style="font-size: 1.5rem; color: #1e293b;">${stats.total || stats.downloaded}</b>
                            </div>
                            <div style="flex: 1; padding: 15px; background: #fff; border: 1px solid #e2e8f0; border-radius: 16px;">
                                <span style="display: block; font-size: 0.65rem; color: #94a3b8; font-weight: 800; text-transform: uppercase;">DESCARGADOS</span>
                                <b style="font-size: 1.5rem; color: #10B981;">${stats.downloaded}</b>
                            </div>
                        </div>
                    </div>
                </div>
            `
        });
    }
}

btnSyncRecibidos.addEventListener('click', () => handleSyncAction('RECIBIDOS'));
btnSyncEmitidos.addEventListener('click', () => handleSyncAction('EMITIDOS'));

btnAts.addEventListener('click', () => {
    if (currentLicenseTier === 2) { // BYPASS TEMPORAL PARA PRUEBAS (Activar Generador ATS sin validación de Tier en servidor)
        showAtsModal();
    } else {
        // MOSTRAR OFERTA PREMIUM SI ES PROFESIONAL
        Swal.fire({
            padding: '0',
            background: '#fff',
            width: '500px',
            allowOutsideClick: false,
            showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
            hideClass: { popup: 'animate__animated animate__fadeOut animate__faster' },
            html: `
                <div style="overflow: hidden; border-radius: 15px;">
                    <!-- Header Premium (Conversión) -->
                    <div style="background: #6d28d9; padding: 40px 20px; text-align: center;">
                        <div style="color: #fff; margin-bottom: 15px;">
                            <span class="material-symbols-outlined" style="font-size: 4.5rem; font-weight: 800;">workspace_premium</span>
                        </div>
                        <h2 style="color: #fff; margin: 0; font-size: 1.4rem; font-weight: 900; letter-spacing: 0.05em; text-transform: uppercase;">FUNCIÓN PREMIUM</h2>
                        <p style="color: rgba(255,255,255,0.85); margin-top: 5px; font-size: 0.8rem; font-weight: 600; text-transform: uppercase; letter-spacing: 0.12em;">Disponible en Suscripción Premium</p>
                    </div>

                    <div style="padding: 30px; text-align: center; color: #334155;">
                        <div style="background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 20px; padding: 25px; margin-bottom: 25px;">
                            <p style="margin: 0; font-size: 1.05rem; font-weight: 700; color: #1e293b; line-height: 1.5;">
                                El generador de ATS XML automático es una herramienta exclusiva para usuarios Premium 💎
                            </p>
                            <p style="margin-top: 10px; font-size: 0.85rem; color: #64748b; font-weight: 500; line-height: 1.6;">
                                Consolida tus compras y ventas de forma masiva en segundos, generando el archivo listo para cargar en el DIMM del SRI.
                            </p>
                        </div>

                        <div style="display: flex; flex-direction: column; gap: 12px; align-items: center;">
                            <button id="upgradeAtsBtn" class="premium-btn-primary" style="width: 100%; height: 55px; font-size: 0.9rem; letter-spacing: 0.05em;">
                                QUIERO SER PREMIUM <span class="material-symbols-outlined" style="vertical-align: middle; font-size: 1.1rem; margin-left: 8px;">rocket_launch</span>
                            </button>
                            <button id="closePremiumBtn" class="premium-btn-danger-outline" style="width: 100%; height: 50px; font-size: 0.8rem; border-color: #e2e8f0; color: #94a3b8;">
                                REGRESAR
                            </button>
                        </div>
                    </div>
                </div>
            `,
            showConfirmButton: false,
            showCancelButton: false,
            didOpen: () => {
                const upgradeBtn = document.getElementById('upgradeAtsBtn');
                const closeBtn = document.getElementById('closePremiumBtn');

                if (upgradeBtn) {
                    upgradeBtn.addEventListener('click', async () => {
                        const ruc = rucInput.value || 'DESCONOCIDO';
                        const info = await window.electronAPI.getLicenseInfo();
                        const hwid = await window.electronAPI.getHwid();
                        const token = (info && info.token) || 'NO GENERADO';

                        const message = encodeURIComponent(`Hola equipo CiroTax \u{1F44B}, deseo *actualizar mi cuenta actual a la Suscripción Premium* para habilitar el *Generador de ATS XML*. Adjunto los datos de mi licencia:\n\n\u{1F4CC} *RUC:* ${ruc}\n\u{1F511} *Token:* ${token}\n\u{1F4BB} *ID Equipo:* ${hwid}`);
                        const whatsappUrl = `https://wa.me/593988068198?text=${message}`;
                        window.electronAPI.openExternal(whatsappUrl);
                    });
                }
                if (closeBtn) {
                    closeBtn.addEventListener('click', () => Swal.close());
                }
            }
        });
    }
});

async function showAtsModal() {
    const ruc = rucInput.value;
    const statsPathEl = document.getElementById('statsPath');

    // Sarah 104 Standard: Siempre permitir selección de carpeta para evitar errores de directorio entre clientes
    const resSelect = await window.electronAPI.selectFolder();
    if (!resSelect || !resSelect.folderPath) return;

    let folderPath = resSelect.folderPath;
    if (statsPathEl) statsPathEl.textContent = folderPath;

    try {
        showLoadingAlert('Escaneando Periodos', 'Analizando tus archivos XML para detectar meses disponibles para el ATS...', 'ASISTENTE PREMIUM ATS');
        const resPeriods = await window.electronAPI.scan104Periods({ folderPath, ruc });
        Swal.close();

        if (!resPeriods || !resPeriods.success) {
            const errorMsg = resPeriods ? resPeriods.error : 'Desconocido';
            if (checkAndHandleRucMismatch(errorMsg)) return;
            return showErrorAlert('Error de Escaneo', 'No se pudieron recuperar los periodos disponibles.');
        }

        const periods = resPeriods.periods;
        if (!periods || periods.length === 0) {
            return showErrorAlert('Carpeta sin Datos', 'No se encontraron carpetas denominadas con el mes (YYYY_MM) para procesar en: ' + folderPath);
        }

        // Filtrar solo los mensuales (YYYY_MM)
        const monthlyPeriods = periods.filter(p => /^\d{4}_\d{1,2}$/.test(p));
        const yearMatch = monthlyPeriods[0]?.split('_')[0] || new Date().getFullYear();

        // Opciones adicionales semestrales (Sarah 104 Standard)
        // Opciones inteligentes de semestres (Sarah 104 Standard)
        const hasS1 = monthlyPeriods.some(p => { const m = parseInt(p.split('_')[1]); return m >= 1 && m <= 6; });
        const hasS2 = monthlyPeriods.some(p => { const m = parseInt(p.split('_')[1]); return m >= 7 && m <= 12; });

        const allOptions = [];
        allOptions.push(...monthlyPeriods.map(p => ({ val: p, label: p.replace('_', ' / ') })));

        if (hasS1) allOptions.push({ val: `${yearMatch}_S1`, label: `1 Enero - Junio / ${yearMatch}` });
        if (hasS2) allOptions.push({ val: `${yearMatch}_S2`, label: `2 Julio - Diciembre / ${yearMatch}` });

        const { value: selectedPeriod } = await Swal.fire({
            title: '',
            padding: '35px',
            background: '#fff',
            showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
            html: `
                <div style="font-family: 'Inter', sans-serif;">
                    <span class="material-symbols-outlined" style="font-size: 56px; color: #9055FD; margin-bottom: 15px;">folder_zip</span>
                    <h2 style="font-size: 1.3rem; font-weight: 800; color: #1E293B; text-transform: uppercase;">Selecciona el Periodo ATS</h2>
                    <p style="font-size: 0.85rem; color: #64748B; margin-bottom: 25px;">Elegia el mes o semestre a consolidar 💎</p>
                    
                    <div class="custom-select-wrapper">
                         <select id="swal-period-select" style="width: 100%; padding: 15px; border-radius: 12px; border: 2px solid #F1F5F9; font-weight: 700; color: #334155; font-size: 1rem; outline: none; transition: border-color 0.3s; background: #F8FAFC;">
                            ${allOptions.map(opt => `<option value="${opt.val}">${opt.label}</option>`).join('')}
                         </select>
                    </div>
                </div>
            `,
            showCancelButton: true,
            confirmButtonText: 'GENERAR XML <span class="material-symbols-outlined" style="vertical-align: middle; font-size: 1.1rem; margin-left: 8px;">save</span>',
            cancelButtonText: 'CANCELAR',
            buttonsStyling: false,
            customClass: {
                confirmButton: 'premium-btn-primary w-full h-[55px] rounded-xl mt-6 font-bold uppercase tracking-widest text-[11px]',
                cancelButton: 'premium-btn-danger-outline w-full h-[55px] rounded-xl mt-2 font-bold uppercase tracking-widest'
            },
            preConfirm: () => {
                return document.getElementById('swal-period-select').value;
            }
        });

        if (!selectedPeriod) return;

        showLoadingAlert('Consolidando XML', `Procesando compras del periodo ${selectedPeriod.replace('_', '/')}...`, 'ASISTENTE PREMIUM ATS');

        const genRes = await window.electronAPI.generateAtsXml({
            folderPath,
            ruc,
            period: selectedPeriod,
            razonSocial: taxpayerName.innerText || 'CONTRIBUYENTE'
        });

        Swal.close();

        if (genRes.success) {
            renderAtsPremiumPreview(genRes.summary, genRes.xmlContent, selectedPeriod, ruc, folderPath, taxpayerName.innerText || 'CONTRIBUYENTE');
        } else {
            showErrorAlert('Error en ATS', genRes.error || 'No se pudo generar el XML consolidado.');
        }

    } catch (e) {
        if (checkAndHandleRucMismatch(e.message)) return;
        showErrorAlert('Error Crítico', e.message);
    }
}

/**
 * Renderiza el Talón Resumen Visual del ATS (Sarah 104 Standard)
 */
function renderAtsPremiumPreview(summary, xmlContent, period, ruc, folderPath, razonSocial) {
    const pStr = period.replace('_', ' / ');
    const compras = summary.compras;
    const ventas = summary.ventas;
    const retEmitidas = summary.retencionesEmitidas;
    const retRecibidas = summary.retencionesRecibidas;

    // Etiquetas para tipos de comprobante
    const docLabels = {
        '01': 'FACTURA',
        '02': 'NOTA DE VENTA',
        '03': 'LIQUIDACIÓN DE COMPRA',
        '04': 'NOTAS DE CRÉDITO',
        '05': 'NOTAS DE DÉBITO',
        '07': 'RETENCIONES'
    };

    let comprasRows = '';
    Object.entries(compras.registros).forEach(([cod, data]) => {
        comprasRows += `
            <tr style="border-bottom: 1px solid #e2e8f0; font-size: 0.75rem;">
                <td style="padding: 5px 10px; font-weight: 800; color: #64748B; width: 60px; text-align: center; background: #f8fafc;">${cod}</td>
                <td style="padding: 5px 10px; font-weight: 700; color: #1E293B; text-align: left;">${docLabels[cod] || 'OTRO'}</td>
                <td style="padding: 5px 10px; font-weight: 800; color: #1E293B; text-align: center;">${data.count}</td>
                <td style="padding: 5px 10px; font-weight: 700; color: #1E293B; text-align: right;">${data.bi0.toFixed(2)}</td>
                <td style="padding: 5px 10px; font-weight: 700; color: #1E293B; text-align: right;">${data.big.toFixed(2)}</td>
                <td style="padding: 5px 10px; font-weight: 700; color: #1E293B; text-align: right;">${data.noObjeto.toFixed(2)}</td>
                <td style="padding: 5px 10px; font-weight: 700; color: #1E293B; text-align: right; background: #f1f5f9;">${data.iva.toFixed(2)}</td>
            </tr>
        `;
    });

    Swal.fire({
        width: '1200px',
        padding: '0',
        background: '#f8fafc',
        showConfirmButton: false,
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
        html: `
            <div style="width: 100%; max-height: 95vh; display: flex; flex-direction: column; background: white; border-radius: 20px; overflow: hidden; font-family: 'Inter', sans-serif; box-shadow: 0 25px 50px -12px rgba(0,0,0,0.15);">
                <!-- Header SRI Style -->
                <div style="background: #fff; padding: 15px 35px; color: #1e3a8a; display: flex; justify-content: space-between; align-items: center; border-bottom: 3px solid #1e3a8a; z-index: 10;">
                    <div style="display: flex; align-items: center; gap: 15px;">
                         <img src="CIROTAX.png" style="height: 35px;">
                         <div style="text-align: left;">
                             <h2 style="margin:0; font-size: 0.9rem; font-weight: 900; color: #1e3a8a; text-transform: uppercase;">Talón Resumen</h2>
                             <p style="margin:0; font-size: 0.65rem; font-weight: 800; color: #64748B;">ANEXO TRANSACCIONAL</p>
                         </div>
                    </div>
                    <div style="text-align: center;">
                        <h1 style="margin:0; font-size: 0.8rem; font-weight: 900; color: #1e3a8a;">SERVICIO DE RENTAS INTERNAS</h1>
                        <p style="margin:0; font-size: 0.65rem; font-weight: 700; color: #64748B;">RUC: ${ruc}</p>
                    </div>
                    <div style="text-align: right;">
                        <p style="margin:0; font-size: 0.65rem; font-weight: 800; color: #64748B; text-transform: uppercase;">Periodo: <span style="color: #1e3a8a; font-weight: 900;">${pStr}</span></p>
                    </div>
                </div>

                <div style="display: flex; flex: 1; min-height: 0;">
                    <!-- Side Label (Diseño Sarah 104) -->
                    <div style="width: 40px; background: #f8fafc; border-right: 1px solid #e2e8f0; display: flex; align-items: center; justify-content: center; position: relative;">
                         <div style="transform: rotate(-90deg); white-space: nowrap; color: #1e3a8a; font-weight: 900; font-size: 0.6rem; letter-spacing: 0.15rem; text-transform: uppercase; opacity: 0.4;">
                            TALÓN RESUMEN ANEXO TRANSACCIONAL
                         </div>
                    </div>

                    <!-- Scrollable Content -->
                    <div style="flex: 1; padding: 15px 35px; overflow-y: auto;" class="style-scrollbar">
                        
                        <!-- COMPRAS TABLE -->
                        <div style="background: #1e3a8a; color: white; padding: 5px 15px; font-size: 0.65rem; font-weight: 900; text-align: center; margin-bottom: 2px;">COMPRAS</div>
                        <table style="width: 100%; border-collapse: collapse; margin-bottom: 12px; border: 1px solid #e2e8f0;">
                            <thead>
                                <tr style="background: #f8fafc; text-transform: uppercase; border-bottom: 2px solid #e2e8f0;">
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; border-right: 1px solid #e2e8f0;">Cod.</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: left; border-right: 1px solid #e2e8f0;">Transacción</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; border-right: 1px solid #e2e8f0;">No. Registros</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right; border-right: 1px solid #e2e8f0;">BI tarifa 0%</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right; border-right: 1px solid #e2e8f0;">BI tarifa diferente 0%</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right; border-right: 1px solid #e2e8f0;">BI No Objeto IVA</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right;">Valor IVA</th>
                                </tr>
                            </thead>
                            <tbody>
                                ${comprasRows}
                                <tr style="background: #fff; border-top: 2px solid #1e3a8a; font-weight: 900; font-size: 0.75rem; color: #1e3a8a;">
                                    <td colspan="2" style="padding: 6px 15px; text-align: right; text-transform: uppercase;">TOTAL:</td>
                                    <td style="padding: 6px; text-align: center; border-left: 1px solid #e2e8f0;">${Object.values(compras.registros).reduce((s, i) => s + i.count, 0)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0;">${compras.totalBi0.toFixed(2)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0;">${compras.totalBig.toFixed(2)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0;">${compras.totalNoObjeto.toFixed(2)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0; background: #f1f5f9;">${compras.totalIva.toFixed(2)}</td>
                                </tr>
                            </tbody>
                        </table>

                        <!-- VENTAS TABLE -->
                        <div style="background: #1e3a8a; color: white; padding: 5px 15px; font-size: 0.65rem; font-weight: 900; text-align: center; margin-bottom: 2px;">VENTAS</div>
                        <table style="width: 100%; border-collapse: collapse; margin-bottom: 12px; border: 1px solid #e2e8f0;">
                            <thead>
                                <tr style="background: #f8fafc; text-transform: uppercase; border-bottom: 2px solid #e2e8f0;">
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; border-right: 1px solid #e2e8f0;">Cod.</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: left; border-right: 1px solid #e2e8f0;">Transacción</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; border-right: 1px solid #e2e8f0;">No. Registros</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right; border-right: 1px solid #e2e8f0;">BI tarifa 0%</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right; border-right: 1px solid #e2e8f0;">BI tarifa diferente 0%</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right; border-right: 1px solid #e2e8f0;">BI No Objeto IVA</th>
                                    <th style="padding: 5px; font-size: 0.55rem; color: #64748B; font-weight: 900; text-align: right;">Valor IVA</th>
                                </tr>
                            </thead>
                            <tbody>
                                ${ventas.nc && ventas.nc.count > 0 ? `
                                <tr style="border-bottom: 1px solid #e2e8f0; font-size: 0.7rem;">
                                    <td style="padding: 4px 10px; font-weight: 800; color: #64748B; width: 60px; text-align: center; background: #f8fafc;">04</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: left;">NOTAS DE CRÉDITO</td>
                                    <td style="padding: 4px 10px; font-weight: 800; color: #1E293B; text-align: center;">${ventas.nc.count}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right;">${ventas.nc.bi0.toFixed(2)}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right;">${ventas.nc.big.toFixed(2)}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right;">${ventas.nc.noObjeto.toFixed(2)}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right; background: #f1f5f9;">${ventas.nc.iva.toFixed(2)}</td>
                                </tr>
                                ` : ''}
                                <tr style="border-bottom: 1px solid #e2e8f0; font-size: 0.7rem;">
                                    <td style="padding: 4px 10px; font-weight: 800; color: #64748B; width: 60px; text-align: center; background: #f8fafc;">18</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: left;">DOCUMENTOS AUTORIZADOS EN VENTAS EXCEPTO ND Y NC</td>
                                    <td style="padding: 4px 10px; font-weight: 800; color: #1E293B; text-align: center;">${ventas.totalRegistros}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right;">${ventas.totalBi0.toFixed(2)}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right;">${ventas.totalBig.toFixed(2)}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right;">${ventas.totalNoObjeto.toFixed(2)}</td>
                                    <td style="padding: 4px 10px; font-weight: 700; color: #1E293B; text-align: right; background: #f1f5f9;">${ventas.totalIva.toFixed(2)}</td>
                                </tr>
                                 <tr style="background: #fff; border-top: 2px solid #1e3a8a; font-weight: 900; font-size: 0.75rem; color: #1e3a8a;">
                                    <td colspan="2" style="padding: 6px 15px; text-align: right; text-transform: uppercase;">TOTAL:</td>
                                    <td style="padding: 6px; text-align: center; border-left: 1px solid #e2e8f0;">${ventas.totalRegistros + (ventas.nc ? ventas.nc.count : 0)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0;">${(ventas.totalBi0 - (ventas.nc ? ventas.nc.bi0 : 0)).toFixed(2)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0;">${(ventas.totalBig - (ventas.nc ? ventas.nc.big : 0)).toFixed(2)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0;">${(ventas.totalNoObjeto - (ventas.nc ? ventas.nc.noObjeto : 0)).toFixed(2)}</td>
                                    <td style="padding: 6px; text-align: right; border-left: 1px solid #e2e8f0; background: #f1f5f9;">${(ventas.totalIva - (ventas.nc ? ventas.nc.iva : 0)).toFixed(2)}</td>
                                </tr>
                            </tbody>
                        </table>

                        <div style="display: grid; grid-template-columns: 1fr 1fr; gap: 15px;">
                            <!-- RETENCIONES EMITIDAS -->
                            <div>
                                <div style="background: #1e3a8a; color: white; padding: 4px 15px; font-size: 0.6rem; font-weight: 900; text-align: center; margin-bottom: 2px;">RETENCIÓN EN LA FUENTE DE IVA</div>
                                <table style="width: 100%; border-collapse: collapse; font-size: 0.65rem; border: 1px solid #e2e8f0;">
                                    <thead style="background: #f8fafc; color: #64748B;">
                                        <tr>
                                            <th style="padding: 4px; text-align: left; border-right: 1px solid #e2e8f0;">Operación / Concepto</th>
                                            <th style="padding: 4px; text-align: right;">Valor Retenido</th>
                                        </tr>
                                    </thead>
                                    <tbody style="color: #334155;">
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">RETENCIÓN IVA 10%</td><td style="padding: 2px 8px; text-align: right;">${retEmitidas.iva10.toFixed(2)}</td></tr>
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">RETENCIÓN IVA 20%</td><td style="padding: 2px 8px; text-align: right;">${retEmitidas.iva20.toFixed(2)}</td></tr>
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">RETENCIÓN IVA 30%</td><td style="padding: 2px 8px; text-align: right;">${retEmitidas.iva30.toFixed(2)}</td></tr>
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">RETENCIÓN IVA 50%</td><td style="padding: 2px 8px; text-align: right;">${retEmitidas.iva50.toFixed(2)}</td></tr>
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">RETENCIÓN IVA 70%</td><td style="padding: 2px 8px; text-align: right;">${retEmitidas.iva70.toFixed(2)}</td></tr>
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">RETENCIÓN IVA 100%</td><td style="padding: 2px 8px; text-align: right;">${retEmitidas.iva100.toFixed(2)}</td></tr>
                                        <tr style="background: #f8fafc; font-weight: 900; color: #1e3a8a;"><td style="padding: 4px 8px; text-align: right;">TOTAL:</td><td style="padding: 4px 8px; text-align: right;">${retEmitidas.total.toFixed(2)}</td></tr>
                                    </tbody>
                                </table>
                            </div>

                            <!-- RETENCIONES RECIBIDAS -->
                            <div>
                                <div style="background: #1e3a8a; color: white; padding: 4px 15px; font-size: 0.6rem; font-weight: 900; text-align: center; margin-bottom: 2px;">RESUMEN DE RETENCIONES QUE LE EFECTUARON</div>
                                <table style="width: 100%; border-collapse: collapse; font-size: 0.65rem; border: 1px solid #e2e8f0;">
                                    <thead style="background: #f8fafc; color: #64748B;">
                                        <tr>
                                            <th style="padding: 4px; text-align: left; border-right: 1px solid #e2e8f0;">Operación / Concepto</th>
                                            <th style="padding: 4px; text-align: right;">Valor Retenido</th>
                                        </tr>
                                    </thead>
                                    <tbody style="color: #334155;">
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">VALOR DE IVA QUE LE HAN RETENIDO</td><td style="padding: 2px 8px; text-align: right; color: #2563EB; font-weight: 700;">${retRecibidas.iva.toFixed(2)}</td></tr>
                                        <tr><td style="padding: 2px 8px; border-bottom: 1px solid #f1f5f9;">VALOR DE RENTA QUE LE HAN RETENIDO</td><td style="padding: 2px 8px; text-align: right; color: #059669; font-weight: 700;">${retRecibidas.renta.toFixed(2)}</td></tr>
                                        <tr style="background: #f8fafc; font-weight: 900; color: #1e3a8a;"><td style="padding: 4px 8px; text-align: right;">TOTAL:</td><td style="padding: 4px 8px; text-align: right;">${(retRecibidas.iva + retRecibidas.renta).toFixed(2)}</td></tr>
                                    </tbody>
                                </table>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Action Bar -->
                <div style="padding: 10px 40px; background: white; border-top: 1px solid #F1F5F9; display: flex; justify-content: center; gap: 15px;">
                    <button id="btn-save-ats-xml" style="width: 240px; height: 40px; border: 2px solid #10B981; color: #10B981; background: white; border-radius: 10px; font-weight: 900; font-size: 0.75rem; cursor: pointer; display: flex; align-items: center; justify-content: center; gap: 8px; transition: all 0.2s; text-transform: uppercase;">
                        GUARDAR ARCHIVO XML ATS
                    </button>
                    <button onclick="Swal.close()" style="width: 160px; height: 40px; border: 2px solid #EF4444; color: #EF4444; background: white; border-radius: 10px; font-weight: 900; font-size: 0.75rem; cursor: pointer; transition: all 0.2s; text-transform: uppercase;">
                        CANCELAR
                    </button>
                </div>
            </div>
        `,
        didOpen: () => {
            const saveBtn = document.getElementById('btn-save-ats-xml');
            if (saveBtn) {
                // Hover effects
                saveBtn.onmouseover = () => { saveBtn.style.background = '#10B981'; saveBtn.style.color = 'white'; };
                saveBtn.onmouseout = () => { saveBtn.style.background = 'white'; saveBtn.style.color = '#10B981'; };

                saveBtn.addEventListener('click', async () => {
                    saveBtn.disabled = true;
                    const filename = `ATS_${period}_${ruc}.xml`;
                    const saveRes = await window.electronAPI.saveAtsXml({
                        xmlContent: xmlContent,
                        filename
                    });

                    if (saveRes.success) {
                        Swal.fire({
                            padding: '0',
                            background: '#ffffff',
                            color: '#1e293b',
                            width: '550px',
                            allowOutsideClick: false,
                            showConfirmButton: false,
                            showClass: { popup: 'animate__animated animate__zoomIn animate__faster' },
                            html: `
                                  <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding: 50px 40px;">
                                      <!-- Minimalist Check Circle Icon (Form 104 Style) -->
                                      <div style="width: 100px; height: 100px; background: #F0FDF4; border: 5px solid #DCFCE7; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 30px;">
                                          <span class="material-symbols-outlined" style="font-size: 55px; font-weight: bold; color: #10B981;">check</span>
                                      </div>

                                      <h2 style="font-size: 2.2rem; font-weight: 900; color: #1e293b; margin: 0 0 15px 0; letter-spacing: -0.02em;">¡XML ATS Generado!</h2>
                                      
                                      <p style="font-size: 1.15rem; color: #64748B; text-align: center; margin-bottom: 45px; line-height: 1.6; max-width: 440px;">
                                          El anexo transaccional simplificado para el periodo <b style="color: #9055FD; font-weight: 900;">${period}</b> se guardó correctamente.
                                      </p>

                                      <div style="display: flex; flex-direction: column; gap: 10px; width: 100%; margin-top: 5px;">
                                          <button id="open-ats-folder-2" style="width: 100%; height: 55px; font-size: 0.85rem; font-weight: 800; border-radius: 12px; background: #9055FD; border: none; color: white; text-transform: uppercase; cursor: pointer; transition: all 0.3s; box-shadow: 0 4px 6px -1px rgba(144, 85, 253, 0.3);">
                                              ABRIR CARPETA 📂
                                          </button>

                                          <button id="close-ats-success-swal" style="width: 100%; height: 55px; font-size: 0.85rem; font-weight: 800; border-radius: 12px; border: 2px solid #ef4444; color: #ef4444; background: white; text-transform: uppercase; cursor: pointer; transition: all 0.3s;">
                                              CERRAR
                                          </button>
                                      </div>
                                  </div>
                              `,
                            didOpen: () => {
                                document.getElementById('open-ats-folder-2').onclick = () => {
                                    window.electronAPI.openExcelFolder(saveRes.filePath);
                                    Swal.close();
                                };
                                document.getElementById('close-ats-success-swal').onclick = () => {
                                    Swal.close();
                                };
                            }
                        });
                    } else {
                        saveBtn.disabled = false;
                        if (saveRes.canceled) return; // FIX: Si es cancelación manual, no mostrar alerta de error
                        showErrorAlert('Error al Guardar', saveRes.error || 'No se pudo guardar el archivo XML.');
                    }
                });
            }
        }
    });
}

// Listener de estado unificado (White Card Standard)
window.electronAPI.onSyncStatus((data) => {
    const statusMain = document.getElementById('status-main');
    if (!statusMain) return;

    const iconEl = document.getElementById('white-card-icon');
    const statusSub = document.getElementById('status-sub');
    const progressFill = document.getElementById('premium-progress-fill');
    const progressWrapper = document.getElementById('premium-progress-wrapper');
    const actionArea = document.getElementById('premium-action-area');
    const timerWrapper = document.getElementById('premium-timer-wrapper');

    const setStatus = (main, sub, dynamicSub) => {
        if (statusMain) statusMain.innerText = main;
        if (statusSub) statusSub.innerHTML = dynamicSub || sub;
    };

    switch (data.step) {
        case 'STARTING':
            setStatus('Preparando asistente', 'El robot está configurando una sesión segura...', data.message);
            const countdownElStart = document.getElementById('premium-reload-countdown');
            if (countdownElStart) countdownElStart.classList.add('hidden');
            if (iconEl) {
                iconEl.style.color = '#9055FD';
                iconEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 44px;">settings_suggest</span>`;
            }
            break;
        case 'CONNECTING':
            setStatus('Estableciendo conexión', 'Validando acceso corporativo en la plataforma SRI.', data.message);
            const countdownElBack = document.getElementById('premium-reload-countdown');
            if (countdownElBack) countdownElBack.classList.add('hidden');
            if (iconEl) {
                iconEl.style.color = '#9055FD';
                iconEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 44px;">encrypted</span>`;
            }
            break;
        case 'CAPTCHA_REQUIRED':
        case 'CAPTCHA':
            setStatus('Intervención Requerida', 'Por favor resuelve el control de seguridad en la ventana...', data.message);
            if (iconEl) {
                iconEl.style.color = '#F59E0B';
                iconEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 44px;">security</span>`;
            }
            if (actionArea) {
                // Habilitar área de acción limpia (solo mensajes)
                actionArea.innerHTML = `
                    <div style="padding: 12px; background: #FFF7ED; border: 1px dashed #FFEDD5; border-radius: 12px; color: #9A3412; font-size: 11px; line-height: 1.4;">
                        El sistema detectó un control de seguridad. Por favor resuélvalo en la ventana emergente para que el robot continúe automáticamente.
                    </div>
                `;
            }
            break;
        case 'TABLE_DETECTED':
            console.log('[App] TABLE_DETECTED recibida. Disparando scrape automático...');
            setStatus('Sincronización Lista', 'Iniciando transferencia de datos masiva...', data.message);
            if (iconEl) {
                iconEl.style.color = '#10B981';
                iconEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 44px;">download_done</span>`;
            }
            // Auto-trigger
            setTimeout(() => {
                const scrapeBtn = document.getElementById('btnStartScrapePremium') || document.getElementById('btnStartScrape');
                if (scrapeBtn) {
                    console.log('[App] Clickeando botón de scrape...');
                    scrapeBtn.click();
                } else {
                    console.error('[App] ERROR: No se encontró el botón de scrape en el DOM.');
                    // Respaldo nuclear: Llamar al IPC directamente si el botón falla
                    window.electronAPI.scrapeSyncTable().then(res => {
                        console.log('[App] Scrape manual de respaldo terminado:', res);
                    });
                }
                if (actionArea) actionArea.innerHTML = '<div style="color: #9055FD; font-weight: 800; padding: 15px; text-transform: uppercase; font-size: 0.75rem; letter-spacing: 2px; background: #EEF2FF; border-radius: 12px; border: 1px dashed #C7D2FE;">Transfiriendo archivos...</div>';
            }, 800);
            break;
        case 'DOWNLOADING':
        case 'SCRAPING':
        case 'PROGRESS':
            let subMessage = `Procesando: <b style="color: #10B981; margin-left: 4px;">${data.current || 0}</b> &nbsp;de&nbsp; <b style="color: #2563EB;">${data.total || '...'}</b>`;

            if (data.presentCount !== undefined && data.missingCount !== undefined) {
                subMessage = `
                    <div style="display: flex; flex-direction: column; gap: 4px;">
                        <div>Procesando: <b>${data.current}</b> de <b>${data.total}</b></div>
                        <div style="font-size: 0.7rem; color: #64748b; font-weight: 700;">
                            <span style="color: #10b981;">YA EN PC: ${data.presentCount}</span> &nbsp;|&nbsp; 
                            <span style="color: #f59e0b;">FALTANTES: ${data.missingCount}</span>
                        </div>
                    </div>
                `;
            }
            setStatus('Sincronizando Archivos', subMessage);

            if (iconEl) {
                iconEl.style.color = '#9055FD';
                iconEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 44px; animation: bounce 1s infinite alternate;">cloud_download</span>`;
            }

            if (actionArea && data.clave) {
                const isExisting = data.state === 'EXISTENTE';
                actionArea.innerHTML = `
                    <div style="display: flex; align-items: center; justify-content: center; gap: 8px; width: 100%;">
                        <div style="font-size: 0.65rem; font-family: monospace; color: #64748b; background: white; padding: 4px 8px; border-radius: 6px; border: 1px solid #e2e8f0; max-width: 250px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap;">
                            ${data.clave}
                        </div>
                        <span style="font-size: 0.6rem; font-weight: 900; padding: 3px 8px; border-radius: 20px; text-transform: uppercase; background: ${isExisting ? '#F0FDF4' : '#F5F3FF'}; color: ${isExisting ? '#15803D' : '#7C3AED'}; border: 1px solid ${isExisting ? '#86EFAC' : '#DDD6FE'};">
                            ${isExisting ? 'En Disco' : 'Bajando...'}
                        </span>
                    </div>
                 `;
            }

            if (progressWrapper) progressWrapper.classList.remove('hidden');
            if (timerWrapper) timerWrapper.classList.remove('hidden');
            if (progressFill && data.total > 0) {
                const pct = Math.min(100, Math.max(5, (data.current / data.total) * 100));
                progressFill.style.width = pct + '%';
            }
            break;
        case 'AUTH_ERROR':
            window.electronAPI.stopSmartSync();
            Swal.close();
            showErrorAlert(
                'Acceso Denegado',
                data.message || 'El SRI rechazó el acceso con la clave proporcionada.',
                'CONTROL DE SEGURIDAD PORTAL SRI'
            );
            break;
        case 'RELOAD_COUNTDOWN':
            setStatus('Asistente en Espera', `Re-configurando filtros para forzar respuesta...`, data.message);
            const countdownEl = document.getElementById('premium-reload-countdown');
            if (countdownEl) {
                countdownEl.classList.remove('hidden');
                countdownEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 14px; vertical-align: middle; margin-right: 4px;">restart_alt</span> RE-INTENTANDO EN ${data.countdown}s...`;
            }
            if (iconEl) {
                iconEl.style.color = '#F59E0B';
                iconEl.innerHTML = `<span class="material-symbols-outlined" style="font-size: 44px; animation: spin 2s linear infinite;">restart_alt</span>`;
            }
            break;
        case 'NO_RESULTS':
            window.electronAPI.stopSmartSync();
            Swal.fire({
                title: 'No se encontraron documentos',
                text: data.message || 'El SRI informa que no existen registros para los filtros seleccionados.',
                icon: 'info',
                allowOutsideClick: false,
                confirmButtonText: 'ENTENDIDO',
                confirmButtonColor: '#9055FD'
            });
            break;
        case 'ERROR':
            window.electronAPI.stopSmartSync();
            Swal.close();
            const errMsg = data.message || 'Ocurrió un error inesperado en el proceso.';
            if (errMsg.includes('MANTENIMIENTO') || errMsg.includes('FUERA DE SERVICIO') || errMsg.includes('ERROR 404') || errMsg.includes('ERROR 500')) {
                showMaintenanceAlert(errMsg);
            } else {
                showErrorAlert(
                    'Sincronizador Detenido',
                    errMsg,
                    'SISTEMA DE SINCRONIZACIÓN'
                );
            }
            break;
    }
});

// ==========================================
// LICENSE DISPLAY LOGIC (Sarah 104)
// ==========================================
async function updateLicenseDisplay() {
    const licenseDaysEl = document.getElementById('licenseDays');
    const licenseExpireEl = document.getElementById('licenseExpire');
    const licenseDisplay = document.getElementById('licenseDisplay');

    if (!licenseDaysEl || !licenseExpireEl || !licenseDisplay) return;

    try {
        const info = await window.electronAPI.getLicenseInfo();

        if (info && info.success && info.expiresAt) {
            const expireDate = new Date(info.expiresAt);
            const now = new Date();
            const diffTime = expireDate - now;
            const diffDays = Math.ceil(diffTime / (1000 * 60 * 60 * 24));

            // Formato Fecha
            const dateStr = expireDate.toLocaleDateString('es-EC', {
                year: 'numeric', month: '2-digit', day: '2-digit'
            });

            // Update Content
            licenseDaysEl.innerHTML = `${diffDays} <span>días</span>`;
            licenseExpireEl.textContent = `Vence: ${dateStr}`;

            // Reset styles
            licenseDisplay.className = 'mt-auto p-5 rounded-2xl border transition-all duration-500';
            const iconBox = document.getElementById('licenseIcon');
            const label = document.getElementById('licenseLabel');

            // --- LÓGICA DE TIER (Profesional / Premium) ---
            currentLicenseTier = info.tier || 1;
            const isPremium = (currentLicenseTier === 2);
            if (label) {
                label.innerText = isPremium ? 'Suscripción Premium 💎' : 'Suscripción Standard';
            }

            // Lock/Unlock ATS y GP visualmente
            const locks = [
                { el: atsLockIcon, premium: true }
            ];

            locks.forEach(lock => {
                if (lock.el) {
                    if (isPremium) lock.el.classList.add('hidden');
                    else lock.el.classList.remove('hidden');
                }
            });

            // Lógica de colores unificada por días (Sarah 104 Standard)
            let sc = 'emerald'; // Default: Verde
            if (diffDays <= 3) {
                sc = 'rose'; // Crítico: Rojo
            } else if (diffDays <= 30) {
                sc = 'amber'; // Aviso: Ámbar
            }

            // Aplicar colores y estilos base según el estado
            licenseDisplay.classList.add(`bg-${sc}-50/40`, `border-${sc}-100/50`);
            if (sc !== 'emerald') {
                licenseDisplay.classList.add(`shadow-[0_0_15px_rgba(${sc === 'amber' ? '245,158,11' : '244,63,94'},0.1)]`);
            }

            if (iconBox) iconBox.className = `w-12 h-12 bg-white rounded-xl border border-${sc}-100 shadow-sm text-${sc}-500 flex items-center justify-center shrink-0`;
            if (label) {
                label.className = `text-[9px] text-${sc}-600 uppercase font-black tracking-widest mb-0.5`;
                label.innerHTML = isPremium ? 'Suscripción Premium <span style="font-size: 10px;">💎</span>' : 'Suscripción Standard';
            }
            licenseDisplay.classList.remove('hidden');
            // --- ALERTA PROACTIVA (Sarah 104) ---
            // --- ALERTA PROACTIVA (Sarah 104) ---
            if (diffDays <= 7 && !sessionStorage.getItem('notifiedExpiration')) {
                const isExpired = diffDays <= 0;
                const isCritical = diffDays <= 3; // 3 días o menos es crítico (Sarah 104 Standard)
                const alertColor = isCritical ? '#f43f5e' : '#f59e0b'; // Rojo para <=3 días, Naranja para 4-7 días

                const hwid = await window.electronAPI.getHwid();
                const token = info.token || 'No identificado';

                Swal.fire({
                    padding: '0',
                    background: '#ffffff',
                    color: '#1e293b',
                    width: '500px',
                    showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
                    title: '',
                    html: `
                            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; padding-top: 30px; padding-bottom: 20px; font-family: 'Inter', sans-serif;">
                                <div style="font-size: 3.5rem; margin-bottom: 15px; color: ${alertColor};">
                                    <span class="material-symbols-outlined" style="font-size: 64px;">${isExpired ? 'error' : 'warning'}</span>
                                </div>
                                <h2 style="font-family: 'Inter', sans-serif; font-size: 1.05rem; font-weight: 800; color: #1e293b; margin: 0 0 12px 0; letter-spacing: -0.025em; text-transform: uppercase; text-align: center; line-height: 1.2;">${isExpired ? 'LICENCIA EXPIRADA' : '¡TU SUSCRIPCIÓN PREMIUM CASI TERMINA!'}</h2>
                                <p style="font-size: 0.95rem; color: #64748b; margin-bottom: 25px; font-weight: 500;">${isExpired ? 'Tu acceso a CIROTAX ha terminado' : ''}</p>
                                
                                <div style="background: #f8fafc; border: 1px solid #e2e8f0; padding: 25px; border-radius: 16px; width: 90%; text-align: center; margin-bottom: 20px;">
                                    <p style="font-size: 1.1rem; color: #1e293b; margin: 0 0 10px 0; font-weight: 600;">
                                        ${isExpired ? 'Renueva ahora para continuar operando.' : `Vence en: <b style="color: ${alertColor}; font-size: 1.3em;">${diffDays} días</b>`}
                                    </p>
                                    <p style="font-size: 0.85rem; color: #64748b; line-height: 1.6;">
                                        Mantén el control total de tus procesos tributarios con una renovación rápida y segura.
                                    </p>
                                </div>

                                <div style="width: 90%;">
                                    <button id="whatsappRenewBtn"
                                       style="width: 100%; display: flex; align-items: center; justify-content: center; gap: 12px; background: #22c55e; color: white; padding: 16px; border-radius: 12px; border: none; font-weight: 800; text-transform: uppercase; font-size: 0.85rem; letter-spacing: 0.05em; transition: all 0.3s ease; box-shadow: 0 10px 20px -5px rgba(34, 197, 94, 0.4); cursor: pointer;">
                                       RENOVAR POR WHATSAPP 📲
                                    </button>
                                </div>
                            </div>
                        `,
                    showConfirmButton: true,
                    confirmButtonText: 'RECORDAR LUEGO',
                    buttonsStyling: false,
                    customClass: {
                        confirmButton: 'w-[90%] py-4 bg-white border-2 border-indigo-100 hover:border-[#9055FD] hover:bg-indigo-50/50 text-[#9055FD] rounded-xl font-bold uppercase tracking-widest text-xs transition-all mt-4 mb-6 outline-none'
                    },
                    allowOutsideClick: false,
                    allowEscapeKey: false,
                    didOpen: () => {
                        const btn = document.getElementById('whatsappRenewBtn');
                        if (btn) {
                            btn.addEventListener('click', () => {
                                const message = encodeURIComponent(`Hola, quisiera renovar mi licencia de CIROTAX (${isExpired ? 'EXPIRADA' : 'POR VENCER'}).\nID Equipo: ${hwid}\nToken Identificador: ${token}`);
                                const whatsappUrl = `https://wa.me/593988068198?text=${message}`;
                                window.electronAPI.openExternal(whatsappUrl);
                            });
                        }
                    }
                });
                sessionStorage.setItem('notifiedExpiration', 'true');
            }
        } else {
            console.warn('[Licensing] No se pudo obtener información de expiración.');
            licenseDisplay.style.display = 'none';
        }
    } catch (error) {
        console.error('Error fetching license info:', error);
        if (licenseDisplay) licenseDisplay.style.display = 'none';
    }
}

async function updateVersionFooter() {
    const versionEl = document.getElementById('app-version-footer');
    if (versionEl) {
        const version = await window.electronAPI.getAppVersion();
        versionEl.textContent = `V${version}`;
    }
}

// Iniciar al cargar
if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', () => {
        updateLicenseDisplay();
        updateInterfaceState(); // Validar estado inicial botones
        updateVersionFooter();
        updateTaxpayerName();
    });
} else {
    updateLicenseDisplay();
    updateInterfaceState();
    updateVersionFooter();
    updateTaxpayerName();
}
document.addEventListener('DOMContentLoaded', () => {
    populateYears();
    updateTaxpayerName();
    // Otras inicializaciones de ser necesario
});

// ==========================================
// LÓGICA DE ACTUALIZACIÓN INTERNA (v2.7.1)
// ==========================================
window.electronAPI.onUpdateAvailable((data) => {
    const hasNotes = data.notes && data.notes.toString().trim().length > 0;

    Swal.fire({
        title: 'Nueva versión disponible',
        html: `
            <div class="text-left space-y-4">
                <p class="text-sm text-slate-600">CIROTAX se ha actualizado a la versión: <b class="text-primary">v${data.version}</b></p>
                
                ${hasNotes ? `
                    <div class="bg-primary/5 p-4 rounded-xl border border-primary/10">
                        <p class="text-[10px] uppercase font-bold text-primary mb-2 tracking-widest">Novedades en esta versión</p>
                        <div class="text-[11px] text-slate-700 space-y-1">
                            ${data.notes}
                        </div>
                    </div>
                ` : `
                    <div class="bg-slate-50 p-4 rounded-xl border border-slate-100 italic">
                        <p class="text-[11px] text-slate-500">Esta actualización incluye mejoras de rendimiento, estabilidad y corrección de errores generales.</p>
                    </div>
                `}
                
                <p class="text-[10px] text-slate-400 italic text-center mt-4">La actualización se descargará de forma segura.</p>
            </div>
        `,
        icon: 'info',
        iconColor: '#9055FD',
        allowOutsideClick: false,
        showCancelButton: true,
        confirmButtonText: 'ACTUALIZAR',
        cancelButtonText: 'MÁS TARDE',
        buttonsStyling: false,
        customClass: {
            actions: 'flex flex-col w-full gap-3 mt-6 px-10',
            confirmButton: 'w-full h-[50px] bg-primary hover:opacity-90 text-white rounded-xl font-bold text-[11px] uppercase tracking-widest shadow-lg shadow-primary/20 outline-none border-0 transition-all',
            cancelButton: 'w-full h-[50px] bg-white border-2 border-[#ef4444] text-[#ef4444] rounded-xl font-bold text-[11px] uppercase tracking-widest outline-none transition-all hover:bg-[#ef4444] hover:text-white'
        }
    }).then((result) => {
        if (result.isConfirmed) {
            // Mostrar modal de progreso
            Swal.fire({
                title: 'Descargando Actualización',
                html: `
                    <div class="mt-4">
                        <div class="w-full bg-slate-100 rounded-full h-2.5 mb-4 overflow-hidden">
                            <div id="updateProgressBar" class="bg-primary h-2.5 rounded-full transition-all duration-300" style="width: 0%"></div>
                        </div>
                        <p id="updateProgressText" class="text-xs font-bold text-primary tracking-widest uppercase">Preparando descarga... 0%</p>
                    </div>
                `,
                allowOutsideClick: false,
                allowEscapeKey: false,
                showConfirmButton: false,
                didOpen: () => {
                    const progressBar = document.getElementById('updateProgressBar');
                    const progressText = document.getElementById('updateProgressText');

                    window.electronAPI.onDownloadProgress((progress) => {
                        if (progressBar) progressBar.style.width = `${progress}%`;
                        if (progressText) progressText.textContent = `Descargando... ${progress}%`;
                    });

                    window.electronAPI.startUpdateDownload(data.downloadUrl).catch(err => {
                        Swal.fire('Error', 'No se pudo descargar la actualización: ' + err.message, 'error');
                    });
                }
            });
        }
    });
});
/**
 * ESCUCHA DE EVENTOS DE SEGURIDAD (Premium UI)
 * Sarah 104 Standard: Control de desvinculación en tiempo real
 */
window.electronAPI.onLicenseRevoked((data) => {
    Swal.fire({
        padding: '0',
        background: '#fff',
        width: '500px',
        allowOutsideClick: false,
        showClass: { popup: 'animate__animated animate__fadeInDown animate__faster' },
        title: '',
        html: `
            <div style="display: flex; flex-direction: column; align-items: center; justify-content: center; color: #334155; padding-top: 35px; padding-bottom: 25px; font-family: 'Inter', sans-serif;">
                <div style="width: 80px; height: 80px; background: #FFF1F2; border-radius: 50%; display: flex; align-items: center; justify-content: center; margin-bottom: 20px; border: 4px solid #FFE4E6; color: #E11D48;">
                    <span class="material-symbols-outlined" style="font-size: 40px; font-weight: bold;">gpp_maybe</span>
                </div>
                <h2 style="font-size: 1.6rem; font-weight: 800; color: #1e293b; margin: 0 0 5px 0; letter-spacing: -0.01em; text-transform: uppercase;">EQUIPO DESVINCULADO</h2>
                <p style="font-size: 0.9rem; color: #94A3B8; margin-bottom: 25px; font-weight: 600; text-transform: uppercase; tracking: 0.1em;">ACCESO REVOCADO</p>
                
                <div style="background: #F8FAFC; border: 1px solid #F1F5F9; padding: 25px; border-radius: 20px; width: 90%; margin-bottom: 20px; box-shadow: 0 4px 6px -1px rgba(0,0,0,0.02);">
                    <p style="margin-bottom: 15px; font-weight: 700; font-size: 1rem; color: #1e293b; text-align: center; line-height: 1.5;">${data.message}</p>
                    <div style="background: white; padding: 15px; border-radius: 12px; border: 1px solid #E2E8F0; text-align: center;">
                        <p style="font-size: 0.85rem; color: #64748B; font-weight: 500; margin: 0;">${data.detail}</p>
                    </div>
                </div>
                <p style="font-size: 0.8rem; color: #94A3B8; padding: 0 30px; line-height: 1.6; text-align: center; font-weight: 500;">
                    El sistema se reiniciará para proteger la integridad de su cuenta.
                </p>
            </div>
        `,
        confirmButtonText: 'ENTENDIDO',
        buttonsStyling: false,
        customClass: {
            confirmButton: 'premium-btn-primary w-[90%] mb-10'
        }
    }).then(() => {
        window.electronAPI.restartApp();
    });
});

/**
 * ESCUCHA DE ACTUALIZACIÓN DE PLAN (Upgrade/Downgrade en Tiempo Real)
 */
window.electronAPI.onLicenseUpdated((data) => {
    console.log('[Licensing] ¡Tu plan ha sido actualizado!', data);
    updateLicenseDisplay(); // Refrescar colores y textos
    updateInterfaceState(); // Habilitar/Deshabilitar funciones como ATS

    Swal.fire({
        icon: 'success',
        title: '¡Suscripción Actualizada!',
        text: 'Tu plan de CIROTAX ha sido actualizado con éxito por el administrador.',
        toast: true,
        position: 'top-end',
        showConfirmButton: false,
        timer: 5000,
        timerProgressBar: true,
        background: '#f8fafc',
        color: '#1e293b'
    });
});

/**
 * Escucha de progreso para validación de anulados
 */
window.electronAPI.onCheckAnnulledProgress((data) => {
    const progressEl = document.getElementById('swal-progress');
    const statusEl = document.getElementById('swal-status');
    if (progressEl) {
        // Formato: 15 / 150
        progressEl.textContent = `${data.current} / ${data.total}`;
    }
    if (statusEl && data.clave) {
        statusEl.textContent = `Validando: ${data.clave.substring(0, 15)}...`;
    }
});


// Botón Gastos Personales (GP)
if (btnGp) {
    btnGp.addEventListener('click', async () => {
        if (!isRucValid() || isProcessing) return;

        const ruc = rucInput.value;

        // Abrir selector de carpeta directamente (Simplificación solicitada por el usuario)
        const result = await window.electronAPI.selectXmlFolder();
        if (!result || !result.folderPath) return;

        try {
            isProcessing = true;
            updateInterfaceState();
            startTimer();

            showLoadingAlert('CLASIFICANDO GASTOS', 'Analizando proveedores y canastas legales...');

            const res = await window.electronAPI.processGp({
                folderPath: result.folderPath,
                ruc: ruc
            });

            stopTimer();

            if (res.success) {
                // Ir directo al visor con el sumario incluido
                renderGpVisor(res.categorized, ruc, result.folderPath, res.summary);
            } else {
                if (res.errorType === 'RUC_MISMATCH') {
                    showRucMismatchAlert(res.expectedRuc, res.foundRuc, true);
                } else {
                    showErrorAlert('ERROR AL CLASIFICAR', res.error || 'No se pudieron procesar los documentos.');
                }
            }

        } catch (e) {
            showErrorAlert('ERROR FATAL', e.message);
        } finally {
            isProcessing = false;
            updateInterfaceState();
        }
    });
}

/**
 * Renderiza el Visor de Detalles para Gastos Personales (Sarah 104 Premium)
 */
function renderGpVisor(docs, ruc, folderPath, summary = {}) {
    const categories = {
        VIVIENDA: { label: 'VIVIENDA', icon: 'home', color: 'text-violet-500', bg: 'bg-violet-50' },
        EDUCACION: { label: 'EDUCACIÓN', icon: 'school', color: 'text-sky-500', bg: 'bg-sky-50' },
        SALUD: { label: 'SALUD', icon: 'health_and_safety', color: 'text-emerald-500', bg: 'bg-emerald-50' },
        ALIMENTACION: { label: 'ALIMENTACIÓN', icon: 'restaurant', color: 'text-orange-600', bg: 'bg-orange-50' },
        VESTIMENTA: { label: 'VESTIMENTA', icon: 'checkroom', color: 'text-pink-500', bg: 'bg-pink-50' },
        TURISMO: { label: 'TURISMO', icon: 'flight_takeoff', color: 'text-indigo-500', bg: 'bg-indigo-50' },
        OTROS: { label: 'OTROS', icon: 'category', color: 'text-slate-400', bg: 'bg-slate-50' }
    };

    // Asignar ID Único Interno para evitar colisiones de Clave (Safe Selection)
    docs.forEach((d, i) => d._id = `gp_${i}`);

    // Calcular IVA Global para la Card Especial
    const totalGlobalIva = docs.reduce((sum, d) => sum + parseFloat(d.montoIva || 0), 0);

    // Helpers de Renderizado Interno (Disponibles para el template HTML)
    const getSummaryHtml = (currentSummary, totalGlobalIva) => {
        return Object.keys(categories).map(catKey => {
            const s = currentSummary[catKey] || { count: 0, total: 0 };
            const config = categories[catKey];
            return `
            <div class="bg-white border border-slate-200/60 p-2.5 rounded-xl shadow-sm flex flex-col min-w-[130px] transition-all hover:shadow-md hover:border-indigo-200 group">
                <div class="flex items-center gap-2 mb-1.5">
                    <div class="w-7 h-7 rounded-lg ${config.bg} flex items-center justify-center">
                        <span class="material-symbols-outlined text-[16px] ${config.color}">${config.icon}</span>
                    </div>
                    <div class="flex flex-col">
                        <span class="text-[7px] font-black uppercase text-slate-400 tracking-widest leading-none">${config.label}</span>
                        <span class="text-[6px] font-bold text-slate-300 mt-0.5">${s.count} docs</span>
                    </div>
                </div>
                <div class="flex items-baseline gap-0.5">
                    <span class="text-[12px] font-black text-slate-800 leading-none">$ ${s.total.toFixed(2)}</span>
                </div>
            </div>
            `;
        }).join('') + `
            <!-- Divider Vertical -->
            <div class="h-10 w-[1px] bg-slate-200 mx-1"></div>
            
            <!-- Card de Impuestos Generados (Verde Esmeralda - Alineado a la derecha) -->
            <div class="ml-auto bg-emerald-600/5 border border-emerald-100 p-2.5 rounded-xl flex flex-col min-w-[150px] transition-all hover:bg-emerald-600/10 group shadow-[0_4px_12px_-4px_rgba(16,185,129,0.1)]">
                <div class="flex items-center gap-2 mb-1.5">
                    <div class="w-7 h-7 rounded-lg bg-emerald-600 flex items-center justify-center">
                        <span class="material-symbols-outlined text-[16px] text-white">account_balance_wallet</span>
                    </div>
                    <div class="flex flex-col">
                        <span class="text-[7px] font-black uppercase text-emerald-600 tracking-widest leading-none">IMPUESTO GENERADOS</span>
                        <span class="text-[6px] font-bold text-emerald-400 mt-0.5">Total Impuestos</span>
                    </div>
                </div>
                <div class="flex items-baseline gap-0.5">
                    <span class="text-[12px] font-black text-emerald-700 leading-none">$ ${totalGlobalIva.toFixed(2)}</span>
                </div>
            </div>
        `;
    };

    const getRowsHtml = (filteredDocs) => {
        if (filteredDocs.length === 0) {
            return `<tr><td colspan="8" class="py-20 text-center text-slate-400 font-bold uppercase tracking-widest text-xs">No hay documentos con este filtro</td></tr>`;
        }
        return filteredDocs.map(d => {
            const cat = categories[d.categoria] || categories.OTROS;
            const totalVal = parseFloat(d.importeTotal || 0);
            return `
                <tr id="row_${d._id}" class="hover:bg-indigo-50/20 transition-colors border-b border-slate-100 group/row">
                    <td class="py-4 px-4 text-center">
                        <input type="checkbox" class="gp-doc-check w-3.5 h-3.5 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500 cursor-pointer" data-id="${d._id}">
                    </td>
                    <td class="py-4 px-4 text-[10px] font-bold text-slate-500">${d.fechaEmision || 'S/N'}</td>
                    <td class="py-4 px-4">
                        <div class="flex flex-col text-left">
                            <span class="text-[10px] font-black text-slate-700 leading-tight block uppercase truncate max-w-[280px]" title="${d.razonSocialEmisor || ''}">${d.razonSocialEmisor || 'PROVEEDOR DESCONOCIDO'}</span>
                            <span class="text-[8px] text-slate-400 font-bold leading-tight mt-1">${d.rucEmisor || ''}</span>
                        </div>
                    </td>
                    <td class="py-4 px-4 text-center">
                        <div class="flex items-center justify-center gap-2 group/cat relative">
                            <div class="inline-flex items-center gap-1.5 px-2.5 py-1 ${cat.bg} rounded-full border border-slate-100">
                                <span class="material-symbols-outlined text-[12px] ${cat.color}">${cat.icon}</span>
                                <span class="text-[8px] font-black uppercase tracking-wider ${cat.color}">${cat.label}</span>
                            </div>
                            <button onclick="window.showInlineReclassify(event, '${d.rucEmisor}', '${(d.razonSocialEmisor || '').replace(/'/g, "\\'")}')" class="w-6 h-6 flex items-center justify-center rounded-lg bg-slate-50 text-slate-400 hover:bg-indigo-600 hover:text-white transition-all shadow-sm cursor-pointer" title="Reclasificar RUC">
                                <span class="material-symbols-outlined text-[14px]">auto_fix_high</span>
                            </button>
                        </div>
                    </td>
                    <td class="py-4 px-4 text-right font-mono text-[11px] font-bold text-slate-600">
                        $ ${parseFloat(d.totalSinImpuestos || 0).toFixed(2)}
                    </td>
                    <td class="py-4 px-4 text-right font-mono text-[11px] font-bold">
                        <span class="${parseFloat(d.montoIva || 0) > 0 ? 'text-indigo-600' : 'text-slate-400 opacity-50'}">
                            $ ${parseFloat(d.montoIva || 0).toFixed(2)}
                        </span>
                    </td>
                    <td class="py-4 px-4 text-right font-mono text-[11px] font-black text-slate-800">$ ${totalVal.toFixed(2)}</td>
                    <td class="py-4 px-4 text-center">
                        <div class="flex items-center justify-center gap-2">
                             <button onclick="window.viewGpXmlDetails(event, '${d._id}')" class="w-8 h-8 bg-amber-50 text-amber-600 rounded-xl hover:bg-amber-600 hover:text-white transition-all flex items-center justify-center shadow-sm" title="Ver Detalles de Productos">
                                <span class="material-symbols-outlined text-sm">list_alt</span>
                            </button>
                            <button onclick="window.electronAPI.openFile('${(d.xmlPath || '').replace(/\\/g, '\\\\')}')" class="w-8 h-8 bg-indigo-50 text-indigo-600 rounded-xl hover:bg-indigo-600 hover:text-white transition-all flex items-center justify-center shadow-sm" title="Ver XML">
                                <span class="material-symbols-outlined text-sm">description</span>
                            </button>
                        </div>
                    </td>
                </tr>
            `;
        }).join('');
    };

    Swal.fire({
        title: '',
        width: '1350px',
        padding: '0',
        background: '#fff',
        showConfirmButton: false,
        allowOutsideClick: false,
        didOpen: () => {
            const fCat = document.getElementById('gpFilterCat');
            const vSearch = document.getElementById('gpSearchEmisor');
            const vBody = document.getElementById('gpTableBody');
            const vCount = document.getElementById('gpDocCount');
            const btnExport = document.getElementById('gpBtnExport');
            const btnClose = document.getElementById('gpBtnClose');

            const applyFilters = () => {
                const catVal = fCat.value;
                const searchVal = (vSearch.value || '').toLowerCase().trim();

                const filtered = docs.filter(d => {
                    const matchCat = catVal === 'ALL' || d.categoria === catVal;
                    const razonSocial = (d.razonSocialEmisor || '').toLowerCase();
                    const rucEmisor = d.rucEmisor || '';
                    const matchSearch = searchVal === '' ||
                        razonSocial.includes(searchVal) ||
                        rucEmisor.includes(searchVal);
                    return matchCat && matchSearch;
                });

                vBody.innerHTML = getRowsHtml(filtered);
                vCount.innerText = `${filtered.length} DOCUMENTOS ENCONTRADOS`;
            };

            const refreshGpUI = () => {
                const sRow = document.getElementById('gpSummaryRow');

                // Recalcular IVA Global al refrescar por si hay cambios en re-clasificación (que en GP no suelen afectar IVA, pero mantenemos consistencia)
                const currentGlobalIva = docs.reduce((sum, d) => sum + parseFloat(d.montoIva || 0), 0);

                if (sRow) sRow.innerHTML = getSummaryHtml(summary, currentGlobalIva);
                applyFilters(); // Refrescar tabla silenciosamente
            };

            if (fCat) fCat.addEventListener('change', applyFilters);
            if (vSearch) vSearch.addEventListener('input', applyFilters);

            // Acción: Exportar Excel
            if (btnExport) {
                btnExport.addEventListener('click', async () => {
                    const statusEl = document.getElementById('gpStatus');
                    try {
                        btnExport.disabled = true;
                        btnExport.innerHTML = '<span class="material-symbols-outlined text-[14px] animate-spin">refresh</span> GENERANDO...';

                        const exportResult = await window.electronAPI.invoke('save-gp-report-excel', {
                            docs,
                            summary,
                            ruc,
                            period: folderPath.split(/[\\/|/]/).pop()
                        });

                        if (exportResult.success) {
                            if (statusEl) {
                                statusEl.innerHTML = `
                                    <div class="flex items-center gap-3">
                                        <span class="text-emerald-600">✅ Reporte guardado con éxito</span>
                                        <button onclick="window.electronAPI.openFile('${exportResult.filePath.replace(/\\/g, '\\\\')}'); document.getElementById('gpStatus').classList.add('opacity-0')" class="text-indigo-600 hover:text-indigo-800 underline decoration-indigo-200 transition-colors">ABRIR REPORTE</button>
                                        <button onclick="window.electronAPI.openExcelFolder('${exportResult.filePath.replace(/\\/g, '\\\\')}'); document.getElementById('gpStatus').classList.add('opacity-0')" class="text-indigo-600 hover:text-indigo-800 underline decoration-indigo-200 transition-colors">ABRIR CARPETA</button>
                                    </div>
                                `;
                                statusEl.classList.remove('opacity-0');
                            }
                        } else if (!exportResult.cancelled) {
                            throw new Error(exportResult.error || 'Error al generar Excel');
                        }
                    } catch (err) {
                        if (statusEl) {
                            statusEl.innerHTML = `<span class="text-red-600">❌ Error: ${err.message}</span>`;
                            statusEl.classList.remove('opacity-0');
                        }
                    } finally {
                        btnExport.disabled = false;
                        btnExport.innerHTML = '<span class="material-symbols-outlined text-[14px]">table_chart</span> GENERAR REPORTE';
                    }
                });
            }

            // GESTIÓN DE SELECCIÓN MASIVA (Control Total)
            const bulkBar = document.getElementById('gpBulkBar');
            const mainToggle = document.getElementById('gpMainToggle');
            const selectedCount = document.getElementById('gpSelectedCount');
            const selectedTotal = document.getElementById('gpSelectedTotal');

            const getSelectedDocs = () => {
                const checks = document.querySelectorAll('.gp-doc-check:checked');
                return Array.from(checks).map(c => c.dataset.id);
            };

            const updateBulkBar = () => {
                const selectedIds = getSelectedDocs();

                // Reset de resaltado de filas
                document.querySelectorAll('.gp-row-selected').forEach(r => r.classList.remove('gp-row-selected', 'bg-indigo-50/40'));

                if (selectedIds.length > 0) {
                    let total = 0;
                    selectedIds.forEach(id => {
                        const d = docs.find(doc => doc._id === id);
                        if (d) {
                            total += parseFloat(d.importeTotal || d.totalFactura || 0);
                            const row = document.getElementById(`row_${id}`);
                            if (row) row.classList.add('gp-row-selected', 'bg-indigo-50/40');
                        }
                    });

                    if (selectedCount) selectedCount.innerText = selectedIds.length;
                    if (selectedTotal) selectedTotal.innerText = total.toFixed(2);

                    bulkBar.classList.remove('opacity-0', 'pointer-events-none', 'translate-y-32');
                    bulkBar.classList.add('translate-y-0');
                } else {
                    bulkBar.classList.add('opacity-0', 'pointer-events-none', 'translate-y-32');
                    bulkBar.classList.remove('translate-y-0');
                }
            };

            if (mainToggle) {
                mainToggle.addEventListener('change', () => {
                    const checks = document.querySelectorAll('.gp-doc-check');
                    checks.forEach(c => c.checked = mainToggle.checked);
                    updateBulkBar();
                });
            }

            // Delegación de eventos para checkboxes individuales
            vBody.addEventListener('change', (e) => {
                if (e.target.classList.contains('gp-doc-check')) {
                    updateBulkBar();
                }
            });

            window.clearSelection = () => {
                if (mainToggle) mainToggle.checked = false;
                const checks = document.querySelectorAll('.gp-doc-check');
                checks.forEach(c => c.checked = false);
                updateBulkBar();
            };

            window.reclassifySelected = async (newCat) => {
                const selectedIds = getSelectedDocs();
                if (selectedIds.length === 0) return;

                try {
                    const uniqueRucs = new Set();
                    selectedIds.forEach(id => {
                        const d = docs.find(doc => doc._id === id);
                        if (d) {
                            d.categoria = newCat;
                            if (d.rucEmisor) uniqueRucs.add(d.rucEmisor);
                        }
                    });

                    // Guardar Reglas Masivamente (Memoria Pro)
                    for (const emisorRuc of Array.from(uniqueRucs)) {
                        await window.electronAPI.invoke('save-gp-user-rule', { ruc: emisorRuc, category: newCat });
                    }

                    // Recalcular Sumario
                    Object.keys(categories).forEach(cat => summary[cat] = { count: 0, total: 0 });
                    docs.forEach(d => {
                        const cat = d.categoria || 'OTROS';
                        const total = parseFloat(d.importeTotal || d.totalFactura || 0);
                        if (summary[cat]) {
                            summary[cat].count++;
                            summary[cat].total += total;
                        }
                    });

                    updateBulkBar();
                    refreshGpUI();

                    // Notificación Interna (No toca Swal)
                    const statusEl = document.getElementById('gpStatus');
                    if (statusEl) {
                        statusEl.innerHTML = `<span class="text-emerald-500 flex items-center justify-center gap-2 animate-pulse"><span class="material-symbols-outlined text-sm">check_circle</span> SE RECLASIFICARON ${selectedIds.length} DOCUMENTOS</span>`;
                        statusEl.classList.remove('opacity-0');
                        setTimeout(() => statusEl.classList.add('opacity-0'), 3000);
                    }
                } catch (e) {
                    showErrorAlert('ERROR', 'No se pudo completar la operación masiva.');
                }
            };

            // RECLASIFICACIÓN INLINE (Sugerencia Salome Moreno - No cierra el modal)
            const inlineMenu = document.getElementById('gpInlineMenu');
            let activeInlineRuc = null;

            window.viewGpXmlDetails = async (event, docId) => {
                const doc = docs.find(d => d._id === docId);
                const overlay = document.getElementById('gpDetailsOverlay');
                if (!doc || !doc.xmlPath || !overlay) return;

                // Crear loader temporal en el overlay
                overlay.innerHTML = `
                    <div class="flex flex-col items-center justify-center h-full gap-4">
                        <div class="w-12 h-12 border-4 border-indigo-100 border-t-indigo-600 rounded-full animate-spin"></div>
                        <p class="text-[10px] font-black text-slate-400 uppercase tracking-widest">Leyendo Comprobante...</p>
                    </div>
                `;
                overlay.classList.remove('hidden');
                setTimeout(() => {
                    overlay.classList.remove('translate-x-full', 'opacity-0');
                    overlay.classList.add('translate-x-0', 'opacity-100');
                }, 10);

                const items = await window.electronAPI.getGpXmlDetails(doc.xmlPath);

                if (!items || items.length === 0) {
                    overlay.innerHTML = `
                         <div class="p-8 h-full flex flex-col justify-center items-center">
                            <span class="material-symbols-outlined text-red-400 text-6xl mb-4">error_outline</span>
                            <h3 class="text-xl font-black text-slate-700 uppercase tracking-tighter">Sin Detalles</h3>
                            <p class="text-slate-400 text-xs font-bold mb-8">No se pudieron extraer los productos de este XML.</p>
                            <button onclick="window.hideGpDetails()" class="premium-btn-primary w-[200px]">REGRESAR AL VISOR</button>
                         </div>
                    `;
                    return;
                }

                const itemsHtml = items.map(item => `
                    <tr class="border-b border-slate-100 hover:bg-slate-50 transition-colors">
                        <td class="py-3 px-6 text-[9px] font-bold text-slate-700 uppercase tracking-tight text-left leading-tight">${item.descripcion}</td>
                        <td class="py-3 px-6 text-[10px] font-mono font-bold text-slate-500 text-center">${item.cantidad}</td>
                        <td class="py-3 px-6 text-[10px] font-mono font-bold text-slate-500 text-right">$ ${item.precioUnitario.toFixed(2)}</td>
                        <td class="py-3 px-6 text-[10px] font-mono font-black text-indigo-600 text-right">$ ${item.precioTotal.toFixed(2)}</td>
                    </tr>
                `).join('');

                overlay.innerHTML = `
                    <div class="flex flex-col h-full">
                        <div class="bg-indigo-600 p-8 text-white flex justify-between items-center shadow-lg">
                            <div class="flex items-center gap-4">
                                <div class="w-12 h-12 bg-white/20 rounded-2xl flex items-center justify-center border border-white/30 backdrop-blur-md">
                                    <span class="material-symbols-outlined text-2xl">inventory_2</span>
                                </div>
                                <div class="text-left">
                                    <h3 class="text-lg font-black uppercase tracking-tighter leading-none m-0">Detalle de Productos</h3>
                                    <div class="flex items-center gap-2 mt-1.5">
                                        <p class="text-[9px] font-bold text-white/70 uppercase tracking-widest truncate max-w-[300px] m-0">${doc.razonSocialEmisor}</p>
                                        <span class="px-2 py-0.5 bg-white/20 rounded-full text-[8px] font-black tracking-widest">${items.length} ÍTEMS</span>
                                    </div>
                                </div>
                            </div>
                            <button onclick="window.hideGpDetails()" class="flex items-center gap-2 px-4 py-2 bg-white/10 hover:bg-white/20 rounded-xl transition-all border border-white/20 text-[10px] font-black uppercase tracking-widest">
                                <span class="material-symbols-outlined text-lg">arrow_back</span>
                                Volver
                            </button>
                        </div>

                        <div class="flex-grow overflow-auto p-8 bg-slate-50/50">
                            <div class="bg-white border border-slate-200 rounded-3xl shadow-xl overflow-hidden mb-8">
                                <div class="max-h-[450px] overflow-auto scroll-slim">
                                    <table class="w-full text-left border-collapse">
                                        <thead class="sticky top-0 bg-slate-100 z-10 border-b border-slate-200">
                                            <tr>
                                                <th class="py-3 px-6 text-[8px] font-black text-slate-400 uppercase tracking-widest">Descripción</th>
                                                <th class="py-3 px-6 text-[8px] font-black text-slate-400 uppercase tracking-widest text-center">Cant.</th>
                                                <th class="py-3 px-6 text-[8px] font-black text-slate-400 uppercase tracking-widest text-right">P. Unit.</th>
                                                <th class="py-3 px-6 text-[8px] font-black text-slate-400 uppercase tracking-widest text-right">Subtotal</th>
                                            </tr>
                                        </thead>
                                        <tbody>${itemsHtml}</tbody>
                                    </table>
                                </div>
                            </div>

                            <!-- Sección de Clasificación Rápida (Estable) -->
                            <div class="bg-white/80 border border-indigo-100 rounded-3xl p-6 backdrop-blur-sm shadow-lg border-t-4 border-t-indigo-500">
                                <div class="flex items-center gap-3 mb-5">
                                    <div class="w-8 h-8 rounded-full bg-indigo-50 flex items-center justify-center">
                                        <span class="material-symbols-outlined text-indigo-600 text-lg">auto_fix_high</span>
                                    </div>
                                    <p class="text-[10px] font-black text-slate-600 uppercase tracking-widest">¿Clasificar este proveedor en otra canasta?</p>
                                </div>
                                <div class="grid grid-cols-3 gap-3">
                                    ${Object.keys(categories).map(k => `
                                        <button onclick="window.confirmInlineReclassifyFromOverlay('${doc.rucEmisor}', '${(doc.razonSocialEmisor || '').replace(/'/g, "\\'")}', '${k}')" 
                                                class="flex items-center gap-3 px-4 py-3 bg-white hover:bg-indigo-50 border border-slate-100 hover:border-indigo-200 rounded-2xl transition-all group/item shadow-sm hover:shadow-md">
                                            <span class="material-symbols-outlined text-[18px] ${categories[k].color} transition-transform group-hover/item:scale-110">${categories[k].icon}</span>
                                            <span class="text-[10px] font-black text-slate-600 uppercase tracking-tight">${categories[k].label}</span>
                                        </button>
                                    `).join('')}
                                </div>
                            </div>
                        </div>
                    </div>
                `;
            };

            window.hideGpDetails = () => {
                const overlay = document.getElementById('gpDetailsOverlay');
                if (!overlay) return;
                overlay.classList.add('translate-x-full', 'opacity-0');
                overlay.classList.remove('translate-x-0', 'opacity-100');
                setTimeout(() => overlay.classList.add('hidden'), 300);
            };

            window.confirmInlineReclassifyFromOverlay = async (ruc, rs, cat) => {
                try {
                    // 1. Actualizar datos locales (Ultra-Rápido)
                    let count = 0;
                    docs.forEach(d => {
                        if (d.rucEmisor === ruc) {
                            d.categoria = cat;
                            count++;
                        }
                    });

                    // 2. Recalcular sumario
                    Object.keys(categories).forEach(k => { summary[k] = { count: 0, total: 0 }; });
                    docs.forEach(d => {
                        const c = d.categoria;
                        if (summary[c]) {
                            summary[c].count++;
                            summary[c].total += parseFloat(d.importeTotal || d.totalFactura || 0);
                        }
                    });
                    Object.keys(summary).forEach(k => summary[k].total = Math.round(summary[k].total * 100) / 100);

                    // 3. Persistencia (Silenciosa - Sin IPC que bloquee)
                    window.electronAPI.invoke('save-gp-user-rule', { ruc, category: cat });

                    // 4. Actualizar UI del Visor
                    refreshGpUI();

                    // 5. CERRAR DETALLE (Volver al visor principal como la varita mágica)
                    window.hideGpDetails();

                    // 6. NOTIFICACIÓN PREMIUM (Cero Intrusión)
                    window.showPremiumToast(rs, `Clasificado: ${cat}`, 'fact_check');

                } catch (e) {
                    console.error('[GP] Error en reclasificación silenciosa:', e);
                }
            };

            window.showInlineReclassify = (event, ruc, rs) => {
                event.stopPropagation();
                activeInlineRuc = ruc;

                const rsEl = document.getElementById('gpInlineRS');
                if (rsEl) rsEl.innerText = rs;

                // Posicionar menú cerca del icono
                const rect = event.currentTarget.getBoundingClientRect();
                inlineMenu.style.top = `${rect.bottom + 5}px`;
                inlineMenu.style.left = `${rect.left - 150}px`;

                inlineMenu.classList.remove('hidden');
                setTimeout(() => {
                    inlineMenu.classList.remove('scale-95', 'opacity-0');
                    inlineMenu.classList.add('scale-100', 'opacity-100');
                }, 10);
            };

            const closeInlineMenu = () => {
                inlineMenu.classList.add('scale-95', 'opacity-0');
                inlineMenu.classList.remove('scale-100', 'opacity-100');
                setTimeout(() => inlineMenu.classList.add('hidden'), 200);
                activeInlineRuc = null;
            };

            // Cerrar menú si se hace clic fuera
            document.addEventListener('click', (e) => {
                if (inlineMenu && !inlineMenu.contains(e.target)) {
                    closeInlineMenu();
                }
            });

            window.confirmInlineReclassify = async (newCat) => {
                if (!activeInlineRuc) return;
                const rucToChange = activeInlineRuc;
                closeInlineMenu();

                try {
                    let count = 0;
                    docs.forEach(d => {
                        if (d.rucEmisor === rucToChange) {
                            d.categoria = newCat;
                            count++;
                        }
                    });

                    // Recalcular Sumario
                    Object.keys(categories).forEach(cat => summary[cat] = { count: 0, total: 0 });
                    docs.forEach(d => {
                        const cat = d.categoria || 'OTROS';
                        const total = parseFloat(d.importeTotal || d.totalFactura || 0);
                        if (summary[cat]) {
                            summary[cat].count++;
                            summary[cat].total += total;
                        }
                    });

                    // Persistir regla
                    await window.electronAPI.invoke('save-gp-user-rule', { ruc: rucToChange, category: newCat });

                    // Notificación Interna (No toca Swal)
                    updateBulkBar();
                    refreshGpUI();

                    // Notificación Premium
                    const rsName = docs.find(d => d.rucEmisor === rucToChange)?.razonSocialEmisor || 'Proveedor';
                    window.showPremiumToast(rsName, `Clasificado: ${newCat}`, 'verified');
                } catch (e) {
                    showErrorAlert('ERROR', 'No se pudo completar la reclasificación.');
                }
            };

            if (btnClose) {
                btnClose.addEventListener('click', () => Swal.close());
            }
        },
        html: `
            <div class="flex flex-col h-[780px] overflow-hidden rounded-2xl font-inter">
                <!-- Header Visor -->
                <div style="background: linear-gradient(135deg, #6366f1, #9055fd);" class="p-8 text-white relative">
                    <div class="flex justify-between items-center relative z-10 text-left">
                        <div class="flex items-center gap-4">
                            <div class="w-12 h-12 bg-white/20 rounded-2xl backdrop-blur-md flex items-center justify-center border border-white/30">
                                <span class="material-symbols-outlined text-3xl">receipt_long</span>
                            </div>
                            <div>
                                <h2 class="text-xl font-black uppercase tracking-tighter leading-none">Visor de Gastos Personales</h2>
                                <p id="gpDocCount" class="text-[10px] font-bold text-white/70 uppercase tracking-widest mt-1">${docs.length} documentos encontrados</p>
                            </div>
                        </div>
                        <div class="text-right">
                            <p class="text-[9px] font-black text-white/60 uppercase tracking-widest mb-1">RUC Consultante</p>
                            <p class="text-sm font-mono font-bold leading-none">${ruc}</p>
                            <div class="mt-2 bg-white/20 px-3 py-1 rounded-lg border border-white/30">
                                <span class="text-[10px] font-black uppercase tracking-widest text-white">${folderPath.split(/[\\/]/).pop() || ''}</span>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Summary Row (Rediseño Slim - Estable) -->
                <div id="gpSummaryRow" class="bg-slate-50/80 backdrop-blur-sm border-b border-slate-100 flex flex-nowrap flex-shrink-0 px-8 py-4 gap-3 overflow-x-auto no-scrollbar items-center">
                    ${getSummaryHtml(summary, totalGlobalIva)}
                </div>

                <!-- Filter Bar -->
                <div class="bg-white border-b border-slate-100 px-8 py-4 flex gap-4 items-center">
                    <div class="flex flex-col">
                        <label class="text-[8px] font-black text-slate-400 uppercase mb-1 ml-1">Canasta Legal</label>
                        <select id="gpFilterCat" class="premium-select-saas !h-8 !text-[10px] !py-0 w-48 !rounded-xl">
                            <option value="ALL">TODAS LAS CANASTAS</option>
                            ${Object.keys(categories).map(k => `<option value="${k}">${categories[k].label}</option>`).join('')}
                        </select>
                    </div>
                    <div class="flex flex-col flex-grow">
                        <label class="text-[8px] font-black text-slate-400 uppercase mb-1 ml-1">Buscar Proveedor / RUC</label>
                        <div class="relative">
                            <input id="gpSearchEmisor" type="text" placeholder="Escribe el nombre del proveedor o RUC..." class="!h-8 !text-[10px] pl-8 pr-4 !rounded-xl border-slate-200 focus:border-indigo-500 bg-white shadow-sm w-full font-bold text-slate-700 outline-none border transition-all">
                            <span class="material-symbols-outlined absolute left-2.5 top-1/2 -translate-y-1/2 text-[14px] text-slate-400">search</span>
                        </div>
                    </div>
                </div>

                <!-- Detalle de Productos Overlay (SaaS Pro - Deslizable) -->
                <div id="gpDetailsOverlay" class="absolute inset-0 bg-white z-[60] flex-col transition-all duration-300 transform translate-x-full hidden opacity-0">
                    <!-- El contenido se inyecta dinámicamente -->
                </div>

                <!-- Table Container -->
                <div class="flex-grow overflow-auto style-scrollbar relative">
                    <table class="w-full text-left border-collapse">
                        <thead class="sticky top-0 bg-white z-20">
                            <tr class="bg-slate-50/80 backdrop-blur-md border-b border-slate-200">
                                <th class="py-4 px-4 w-10 text-center">
                                    <input type="checkbox" id="gpMainToggle" class="w-4 h-4 rounded border-slate-300 text-indigo-600 focus:ring-indigo-500 cursor-pointer">
                                </th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest">Emisión</th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest">Proveedor / RUC</th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-center">Canasta</th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-right">Subtotal</th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-right">IVA</th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-right">Total</th>
                                <th class="py-4 px-4 text-[9px] font-black text-slate-400 uppercase tracking-widest text-center">Acciones</th>
                            </tr>
                        </thead>
                        <tbody id="gpTableBody" class="bg-white">
                            ${getRowsHtml(docs)}
                        </tbody>
                    </table>
                </div>

                <!-- Footer Acciones -->
                <div class="p-6 bg-slate-50 border-t border-slate-100 flex flex-col items-center gap-4">
                    <div id="gpStatus" class="text-[10px] font-bold text-center h-4 transition-all opacity-0"></div>
                    <div class="flex justify-center gap-4 w-full">
                        <button id="gpBtnExport" class="premium-btn-primary w-[250px] !m-0 flex items-center justify-center gap-2">
                            <span class="material-symbols-outlined text-[14px]">table_chart</span>
                            GENERAR REPORTE
                        </button>
                        <button id="btnCloseVisor" class="premium-btn-danger-outline w-[250px] !m-0" onclick="Swal.close()">
                            CERRAR
                        </button>
                    </div>
                </div>
            </div>

            <!-- Bulk Action Bar (SaaS Tech Premium - Deep Float) -->
            <div id="gpBulkBar" class="fixed bottom-12 left-1/2 -translate-x-1/2 bg-slate-950/90 backdrop-blur-3xl border border-white/10 shadow-[0_32px_64px_-16px_rgba(0,0,0,0.8)] rounded-full px-6 py-2.5 flex items-center gap-6 z-[100001] transition-all duration-500 transform translate-y-32 opacity-0 pointer-events-none w-max border-t-white/20">
                <!-- Left Section: Stats -->
                <div class="flex items-center gap-4">
                    <div class="flex flex-col items-center">
                        <span id="gpSelectedCount" class="text-[12px] font-black text-indigo-400 leading-none">0</span>
                        <span class="text-[7px] font-bold text-slate-500 uppercase tracking-tighter">Items</span>
                    </div>
                    <div class="h-6 w-[1px] bg-white/10"></div>
                    <div class="flex flex-col items-end min-w-[70px]">
                        <span class="text-[7px] font-black text-slate-500 uppercase leading-none mb-1">Total Seleccionado</span>
                        <span class="text-[13px] font-mono font-black text-white leading-none tracking-tighter tabular-nums">$ <span id="gpSelectedTotal">0.00</span></span>
                    </div>
                </div>

                <!-- Divider -->
                <div class="h-8 w-[1px] bg-white/10"></div>

                <!-- Middle Section: Actions -->
                <div class="flex items-center gap-2 overflow-x-auto no-scrollbar style-scrollbar-hidden py-1">
                    ${Object.keys(categories).map(k => `
                        <button onclick="window.reclassifySelected('${k}')" class="flex items-center gap-2 px-3.5 py-1.5 bg-white/5 hover:bg-indigo-600 border border-white/5 hover:border-indigo-400 rounded-xl text-[9px] font-bold text-slate-300 hover:text-white transition-all uppercase tracking-wide whitespace-nowrap group/chip">
                            <span class="material-symbols-outlined text-[15px] text-slate-500 group-hover/chip:text-white transition-all">${categories[k].icon}</span>
                            ${categories[k].label}
                        </button>
                    `).join('')}
                </div>

                <!-- Divider -->
                <div class="h-8 w-[1px] bg-white/10"></div>

                <!-- Right Section: Close -->
                <button onclick="window.clearSelection()" class="w-8 h-8 flex items-center justify-center bg-white/5 hover:bg-red-500/20 text-slate-500 hover:text-red-400 rounded-lg transition-all border border-white/5 group/close">
                    <span class="material-symbols-outlined text-[18px] group-hover/close:rotate-90 transition-transform duration-300">close</span>
                </button>
            </div>

            <!-- Menú Inline Personalizado (No cierra el Swal) -->
            <div id="gpInlineMenu" class="fixed z-[100000] bg-slate-950/95 backdrop-blur-2xl border border-white/10 shadow-2xl rounded-2xl p-2 hidden scale-95 opacity-0 transition-all duration-300">
                <div class="flex flex-col gap-1 min-w-[220px]">
                    <div class="px-3 py-2.5 border-b border-white/5 mb-1.5">
                        <span class="text-[8px] font-black text-slate-500 uppercase tracking-widest leading-tight block mb-1">Reclasificar RUC a:</span>
                        <span id="gpInlineRS" class="text-[11px] font-black text-indigo-400 uppercase leading-tight block truncate max-w-[190px]">...</span>
                    </div>
                    ${Object.keys(categories).map(k => `
                        <button onclick="window.confirmInlineReclassify('${k}')" class="flex items-center gap-3 px-3 py-2.5 hover:bg-indigo-600 rounded-xl text-left transition-all group/item w-full">
                            <span class="material-symbols-outlined text-[16px] text-slate-500 group-hover/item:text-white transition-transform group-hover/item:scale-110">${categories[k].icon}</span>
                            <span class="text-[10px] font-bold text-slate-300 group-hover/item:text-white uppercase tracking-wider">${categories[k].label}</span>
                        </button>
                    `).join('')}
                </div>
            </div>
        `
    });
}
