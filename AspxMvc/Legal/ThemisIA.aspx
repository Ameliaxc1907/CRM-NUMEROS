<%@ Page Title="Themis IA - Asistente Jurídico" Language="C#" MasterPageFile="~/Site1.Master" AutoEventWireup="true" %>
<script runat="server">
    protected string NombreUsuario = "Abogada";
    protected string SaludoLocal = "Buenas tardes";
    protected override void OnPreInit(EventArgs e)
    {
        Session["modulo"] = "LEGAL";
        base.OnPreInit(e);
    }
    protected void Page_Load(object sender, EventArgs e)
    {
        string u = Convert.ToString(Session["userName"] ?? Session["usuario"] ?? "").Trim();
        if (!string.IsNullOrEmpty(u)) NombreUsuario = u;
        int h = DateTime.Now.Hour;
        SaludoLocal = h < 12 ? "Buenos días" : (h < 19 ? "Buenas tardes" : "Buenas noches");
    }
</script>
<asp:Content ID="Content1" ContentPlaceHolderID="head" runat="server">
    <link rel="preconnect" href="https://fonts.googleapis.com" />
    <link rel="preconnect" href="https://fonts.gstatic.com" crossorigin="anonymous" />
    <link href="https://fonts.googleapis.com/css2?family=Inter:wght@400;500;600;700;800&display=swap" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <script src="LegalSwalFix.js?v=20261211-capa"></script>
    <link href="<%= ResolveUrl("~/Legal/themis-ia.css?v=20261214-v8") %>" rel="stylesheet" />
</asp:Content>
<asp:Content ID="Content2" ContentPlaceHolderID="MainContent" runat="server">
    <div id="thRoot" class="themis-ui rail-hidden ctx-hidden" data-user-initial="<%= HttpUtility.HtmlAttributeEncode(NombreUsuario.Substring(0, 1).ToUpperInvariant()) %>">
        <!-- 1. Historial plegable -->
        <aside class="th-rail" id="thRail" aria-label="Historial de consultas">
            <div class="th-rail-brand">
                <span>Historial de consultas</span>
            </div>
            <button type="button" id="thBtnNew" class="th-btn-new">
                <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><path d="M12 5v14M5 12h14"/></svg>
                Nueva consulta
            </button>

            <input type="search" id="thSearchHist" class="th-search-inp" placeholder="Buscar en mis consultas" aria-label="Buscar en mis consultas" />

            <div class="th-hist-list" id="thHistorial">
                <div style="font-size:12.5px;color:var(--text-sec);padding:6px;">Cargando...</div>
            </div>

            <div class="th-rail-foot">
                <div class="th-pii-row">
                    <div>
                        <div class="th-pii-title" id="thPiiLbl">Proteger RUC y cédulas</div>
                        <div class="th-pii-help">Oculta datos personales antes de analizar</div>
                    </div>
                    <input type="hidden" id="thChkPii" value="1" />
                    <button type="button" id="thSwitchPii" class="th-switch" role="switch" aria-checked="true" aria-labelledby="thPiiLbl"></button>
                </div>
                <div class="th-foot-row" id="thPrivRow">
                    <span>Autorización</span>
                    <button type="button" id="thPrivBtn" class="th-priv-pill th-priv-ok">Permitido</button>
                </div>
            </div>
        </aside>

        <!-- 2. Área principal -->
        <section class="th-main is-home" id="thMain">
            <header class="th-topbar">
                <div class="th-topbar-left">
                    <button type="button" id="thBtnToggleRail" class="th-icon-btn" title="Historial de consultas" aria-label="Historial de consultas" aria-controls="thRail" aria-expanded="false">
                        <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" aria-hidden="true"><rect x="3" y="4" width="18" height="16" rx="3"/><path d="M9 4v16"/></svg>
                    </button>
                    <div class="th-topbar-brand">
                        <span class="th-brand-mark" aria-hidden="true">
                            <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="m16 16 3-8 3 8c-.87.65-1.92 1-3 1s-2.13-.35-3-1Z"/><path d="m2 16 3-8 3 8c-.87.65-1.92 1-3 1s-2.13-.35-3-1Z"/><path d="M7 21h10"/><path d="M12 3v18"/><path d="M3 7h2c2 0 5-1 7-2 2 1 5 2 7 2h2"/></svg>
                        </span>
                        <div>
                            <h2 class="th-brand-title">Themis IA</h2>
                            <span class="th-brand-subtitle">Tu asistente jurídico inteligente</span>
                        </div>
                    </div>
                    <button type="button" id="thBtnNewInline" class="th-btn-outline" title="Iniciar nueva consulta">
                        <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><path d="M12 5v14M5 12h14"/></svg>
                        Nueva
                    </button>
                </div>

                <div class="th-topbar-right">
                    <div class="th-model-wrap" id="thModelWrapTop">
                        <button type="button" class="th-model-pill th-model-trigger" aria-haspopup="true" aria-expanded="false">
                            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M12 2a4.5 4.5 0 0 0-3.89 2.25L4.5 10.5a4.5 4.5 0 0 0 0 4.5l3.61 6.25A4.5 4.5 0 0 0 12 22a4.5 4.5 0 0 0 3.89-2.25L19.5 13.5a4.5 4.5 0 0 0 0-4.5L15.89 2.75A4.5 4.5 0 0 0 12 2Z"/><circle cx="12" cy="12" r="2.2"/></svg>
                            <span class="th-model-name">OpenAI</span>
                            <span id="thModelPill" style="display:none;font-size:11px;color:var(--text-sec);font-weight:500;"></span>
                            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m6 9 6 6 6-6"/></svg>
                        </button>
                        <div class="th-model-menu" role="menu">
                            <button type="button" class="th-model-opt active" data-provider="openai">
                                <span>OpenAI <small id="thModelSub" style="color:var(--text-sec);display:block;font-weight:400;"></small></span>
                                <span class="th-model-tag">Activo</span>
                            </button>
                            <button type="button" class="th-model-opt" data-provider="claude" style="display:none;" disabled title="Disponible al configurar clave en Configuración">
                                <span>Claude (Anthropic)</span>
                                <span class="th-model-tag soon">Próximamente</span>
                            </button>
                            <button type="button" class="th-model-opt" data-provider="gemini" style="display:none;" disabled title="Disponible al configurar clave en Configuración">
                                <span>Gemini</span>
                                <span class="th-model-tag soon">Próximamente</span>
                            </button>
                        </div>
                    </div>

                    <button type="button" id="thBtnCtxDrawer" class="th-btn-outline" aria-controls="thContextDrawer" aria-expanded="false" title="Panel de contexto jurídico">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" aria-hidden="true"><path d="m12 3 9 5-9 5-9-5 9-5Z"/><path d="m3 12 9 5 9-5"/><path d="m3 16 9 5 9-5"/></svg>
                        Contexto jurídico
                    </button>

                    <button type="button" id="thBtnFull" class="th-icon-btn" title="Pantalla completa" aria-label="Pantalla completa">
                        <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M8 3H5a2 2 0 0 0-2 2v3m18 0V5a2 2 0 0 0-2-2h-3m0 18h3a2 2 0 0 0 2-2v-3M3 16v3a2 2 0 0 0 2 2h3"/></svg>
                    </button>
                </div>
            </header>

            <div id="thAlertKey" class="th-alert-key" style="display:none;">
                <strong>Falta la OpenAI API Key:</strong> configura <code>OpenAI:ApiKey</code> en <code>Web.config</code> para activar las consultas en vivo.
            </div>

            <div class="th-stream" id="thStream">
                <!-- Pantalla de bienvenida (Ref 1) -->
                <div class="th-welcome" id="thWelcome">
                    <div class="th-welcome-top">
                        <div class="th-home-hello">
                            <img src="<%= ResolveUrl("~/Legal/img/themis-avatar.png") %>" alt="Themis IA" class="th-avatar-lg" />
                            <div class="th-hero-copy">
                                <div class="th-hero-brand">
                                    <h1>Themis <span>IA</span></h1>
                                    <p>Tu asistente jurídico inteligente</p>
                                </div>
                                <div class="th-hero-greeting">
                                    <h2 id="thSaludo">¡<%= HttpUtility.HtmlEncode(SaludoLocal) %>, <%= HttpUtility.HtmlEncode(NombreUsuario) %>!</h2>
                                    <p>¿En qué puedo ayudarte hoy?</p>
                                </div>
                            </div>
                        </div>

                        <div class="th-welcome-model th-model-wrap" id="thModelWrapWelcome">
                            <button type="button" class="th-model-pill th-model-trigger" aria-haspopup="true" aria-expanded="false">
                                <span class="th-model-label">Modelo de IA</span>
                                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="M12 2a4.5 4.5 0 0 0-3.89 2.25L4.5 10.5a4.5 4.5 0 0 0 0 4.5l3.61 6.25A4.5 4.5 0 0 0 12 22a4.5 4.5 0 0 0 3.89-2.25L19.5 13.5a4.5 4.5 0 0 0 0-4.5L15.89 2.75A4.5 4.5 0 0 0 12 2Z"/><circle cx="12" cy="12" r="2.2"/></svg>
                                <span class="th-model-name">OpenAI</span>
                                <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m6 9 6 6 6-6"/></svg>
                            </button>
                            <div class="th-model-menu" role="menu">
                                <button type="button" class="th-model-opt active" data-provider="openai">
                                    <span>OpenAI <small class="th-model-sub-w" style="color:var(--text-sec);display:block;font-weight:400;"></small></span>
                                    <span class="th-model-tag">Activo</span>
                                </button>
                                <button type="button" class="th-model-opt" data-provider="claude" style="display:none;" disabled>
                                    <span>Claude (Anthropic)</span>
                                    <span class="th-model-tag soon">Próximamente</span>
                                </button>
                                <button type="button" class="th-model-opt" data-provider="gemini" style="display:none;" disabled>
                                    <span>Gemini</span>
                                    <span class="th-model-tag soon">Próximamente</span>
                                </button>
                            </div>
                        </div>
                    </div>

                    <div class="th-home-actions" aria-label="Accesos rápidos">
                        <button type="button" data-mode="REVISAR_CONTRATO" data-context="CTR">
                            <span class="th-action-icon" aria-hidden="true">
                                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8Z"/><path d="M14 2v6h6"/><path d="M8 13h8M8 17h5"/></svg>
                            </span>
                            <span class="th-action-lbl">Consultar contratos</span>
                            <svg class="th-action-chev" width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg>
                        </button>
                        <button type="button" data-mode="RESUMIR" data-context="EXP">
                            <span class="th-action-icon" aria-hidden="true">
                                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><path d="M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13c0 1.1.9 2 2 2Z"/></svg>
                            </span>
                            <span class="th-action-lbl">Buscar expedientes</span>
                            <svg class="th-action-chev" width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg>
                        </button>
                        <button type="button" data-mode="RESUMIR" data-attach>
                            <span class="th-action-icon" aria-hidden="true">
                                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8Z"/><path d="M14 2v6h6"/><path d="M9 13h6M9 17h6M9 9h1"/></svg>
                            </span>
                            <span class="th-action-lbl">Resumir documentos</span>
                            <svg class="th-action-chev" width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg>
                        </button>
                        <button type="button" data-mode="EXTRAER_FECHAS" data-context="CTR">
                            <span class="th-action-icon" aria-hidden="true">
                                <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18"/><path d="M8 14h.01M12 14h.01M16 14h.01M8 18h.01M12 18h.01"/></svg>
                            </span>
                            <span class="th-action-lbl">Revisar vencimientos</span>
                            <svg class="th-action-chev" width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m9 18 6-6-6-6"/></svg>
                        </button>
                    </div>
                </div>

                <!-- Hilo de conversación (Ref 2) -->
                <div class="th-thread" id="thThread" style="display:none;"></div>
            </div>

            <!-- Flujo visual de revisión contractual (Ref 3) -->
            <div class="th-review-view" id="thReviewView" aria-label="Revisión contractual"></div>

            <!-- Compositor compacto fijo abajo -->
            <div class="th-composer-wrap">
                <div class="th-composer">
                    <div id="thCtxPanel" class="th-ctx-pills" style="display:none;">
                        <div class="th-modo-wrap">
                            <input type="hidden" id="thModo" value="REVISAR_CONTRATO" />
                            <button type="button" id="thModoBtn" class="th-btn-sm">Revisar contrato ▾</button>
                            <div id="thModoMenu" class="th-modo-menu">
                                <button type="button" class="th-modo-opt" data-val="REVISAR_CONTRATO">Revisar contrato</button>
                                <button type="button" class="th-modo-opt" data-val="COMPARAR_VERSIONES">Comparar versiones</button>
                                <button type="button" class="th-modo-opt" data-val="EXTRAER_FECHAS">Extraer fechas y oblig.</button>
                                <button type="button" class="th-modo-opt" data-val="RESUMIR">Resumir expediente</button>
                                <button type="button" class="th-modo-opt" data-val="BORRADOR_BIBLIOTECA">Borrador / Biblioteca</button>
                            </div>
                        </div>
                        <div class="th-ctx-unified" id="thCtxUnified">
                            <input type="search" id="thCtxSearch" class="th-ctx-search" placeholder="Buscar contrato, expediente o norma..." autocomplete="off" />
                            <div id="thCtxMenu" class="th-ctx-menu">
                                <div class="th-ctx-tabs" id="thCtxTabs">
                                    <button type="button" class="th-ctx-tab active" data-tab="CTR">Contratos</button>
                                    <button type="button" class="th-ctx-tab" data-tab="EXP">Expedientes</button>
                                    <button type="button" class="th-ctx-tab" data-tab="BIB">Biblioteca</button>
                                </div>
                                <div class="th-ctx-list" id="thCtxList"></div>
                            </div>
                        </div>
                        <div class="th-ctx-chips" id="thCtxChips"></div>
                        <select id="thVersion1" class="th-ctx-sel th-ctx-ver" style="display:none;" title="Versión principal"><option value="0">Última versión</option></select>
                        <select id="thVersion2" class="th-ctx-sel th-ctx-ver" style="display:none;" title="Comparar contra"><option value="0">Comparar vs...</option></select>
                        <div style="display:none;">
                            <select id="thExpediente" class="th-ctx-sel" title="Expediente"><option value="0">Sin expediente</option></select>
                            <select id="thContrato" class="th-ctx-sel" title="Contrato"><option value="0">Sin contrato</option></select>
                            <select id="thBiblioteca" class="th-ctx-sel" title="Biblioteca Jurídica"><option value="0">Biblioteca general</option></select>
                        </div>
                    </div>

                    <div id="thFileChip" style="display:none;margin-bottom:8px;"></div>
                    <div id="thSmartPrompts" class="th-smart-prompts" style="display:none;"></div>
                    <textarea id="thPrompt" class="th-prompt-inp" rows="1" aria-label="Mensaje o consulta" placeholder="Escribe aquí tu mensaje o consulta..."></textarea>

                    <div class="th-composer-foot">
                        <div class="th-attach-zone">
                            <input type="file" id="thArchivo" multiple accept=".pdf,.doc,.docx,.xls,.xlsx,.xlsm,.csv,.txt,.md,.json,.xml,.eml,.html,.htm,.png,.jpg,.jpeg,.webp" style="display:none;" />
                            <button type="button" id="thBtnAttach" class="th-btn-attach" aria-label="Adjuntar archivos" title="Adjuntar PDF, Word, Excel, texto o imágenes">
                                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" aria-hidden="true"><path d="m21.44 11.05-9.19 9.19a6 6 0 0 1-8.49-8.49l8.57-8.57A4 4 0 1 1 18 8.84l-8.59 8.57a2 2 0 0 1-2.83-2.83l8.49-8.48"/></svg>
                            </button>
                            <button type="button" id="thBtnCtx" class="th-btn-attach" aria-label="Seleccionar contexto" aria-controls="thCtxPanel" aria-expanded="false" title="Seleccionar expediente, contrato o biblioteca">
                                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" aria-hidden="true"><path d="M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13c0 1.1.9 2 2 2Z"/></svg>
                            </button>
                            <button type="button" id="thBtnMic" class="th-btn-attach" aria-label="Dictar por voz" title="Dictar por voz (notas de audiencia o tareas)">
                                <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9" aria-hidden="true"><path d="M12 2a3 3 0 0 0-3 3v7a3 3 0 0 0 6 0V5a3 3 0 0 0-3-3Z"/><path d="M19 10v2a7 7 0 0 1-14 0v-2"/><line x1="12" y1="19" x2="12" y2="22"/></svg>
                            </button>
                            <select id="thMicLang" aria-label="Idioma de dictado" title="Idioma del dictado por voz" style="height:28px;border:1px solid #E5DFD3;border-radius:8px;background:#FAF8F4;color:#475569;font-size:11px;font-weight:600;padding:0 6px;cursor:pointer;">
                                <option value="es-EC">ES</option>
                                <option value="en-US">EN</option>
                                <option value="pt-BR">PT</option>
                                <option value="fr-FR">FR</option>
                            </select>
                        </div>
                        <button type="button" id="thBtnEnviar" class="th-btn-send">
                            Enviar
                            <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m22 2-7 20-4-9-9-4Z"/><path d="M22 2 11 13"/></svg>
                        </button>
                    </div>
                </div>

                <div class="th-legal-foot">
                    Themis IA puede cometer errores. Verifica la información importante antes de tomar decisiones.
                </div>
            </div>
        </section>

        <!-- 3. Panel derecho desplegable de Contexto jurídico (Ref 2) -->
        <aside class="th-ctx-drawer" id="thContextDrawer" aria-label="Contexto jurídico">
            <div class="th-ctx-drawer-head">
                <div class="th-ctx-drawer-title">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="m12 3 9 5-9 5-9-5 9-5Z"/><path d="m3 12 9 5 9-5"/><path d="m3 16 9 5 9-5"/></svg>
                    <span>Contexto jurídico</span>
                </div>
                <button type="button" id="thBtnCloseCtxDrawer" class="th-icon-btn" style="width:28px;height:28px;" title="Cerrar panel" aria-label="Cerrar panel de contexto">
                    <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><path d="M18 6 6 18M6 6l12 12"/></svg>
                </button>
            </div>
            <div id="thCtxDrawerBody"></div>
        </aside>
    </div>

    <script>
        (function () {
            var HANDLER = '<%= ResolveUrl("~/Legal/ThemisIaHandler.ashx") %>';
            var URL_CONTRATOS = '<%= ResolveUrl("~/Legal/Contratos.aspx") %>';
            var URL_ASUNTOS = '<%= ResolveUrl("~/Legal/Asuntos.aspx") %>';
            var URL_FICHA = '<%= ResolveUrl("~/Legal/FichaAsunto.aspx") %>';
            var AVATAR_URL = '<%= ResolveUrl("~/Legal/img/themis-avatar.png") %>';

            var ICO = {
                doc: '<svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8Z"/><path d="M14 2v6h6"/></svg>',
                folder: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.9"><path d="M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13c0 1.1.9 2 2 2Z"/></svg>',
                eye: '<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7Z"/><circle cx="12" cy="12" r="3"/></svg>',
                compare: '<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M16 3h5v5M4 20 21 3M21 16v5h-5M15 15l6 6M4 4l5 5"/></svg>',
                shield: '<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10Z"/></svg>',
                check: '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2"><path d="M20 6 9 17l-5-5"/></svg>',
                checks: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M18 6 7 17l-5-5"/><path d="m22 10-7.5 7.5L13 16"/></svg>',
                info: '<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/></svg>',
                chevDown: '<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m6 9 6 6 6-6"/></svg>',
                chevRight: '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m9 18 6-6-6-6"/></svg>',
                extLink: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/><path d="M15 3h6v6"/><path d="M10 14 21 3"/></svg>',
                edit: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17 3a2.85 2.83 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5Z"/></svg>',
                trash: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M18 6 6 18M6 6l12 12"/></svg>',
                back: '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m12 19-7-7 7-7"/><path d="M19 12H5"/></svg>',
                clock: '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/></svg>',
                layers: '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m12 3 9 5-9 5-9-5 9-5Z"/><path d="m3 12 9 5 9-5"/></svg>',
                userCheck: '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="m16 11 2 2 4-4"/></svg>',
                download: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><path d="m7 10 5 5 5-5"/><path d="M12 15V3"/></svg>',
                printer: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M6 18H4a2 2 0 0 1-2-2v-5a2 2 0 0 1 2-2h16a2 2 0 0 1 2 2v5a2 2 0 0 1-2 2h-2"/><path d="M6 9V3h12v6"/><rect x="6" y="14" width="12" height="8"/></svg>',
                fileClip: '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="m21.44 11.05-9.19 9.19a6 6 0 0 1-8.49-8.49l8.57-8.57A4 4 0 1 1 18 8.84l-8.59 8.57a2 2 0 0 1-2.83-2.83l8.49-8.48"/></svg>'
            };

            (function () {
                var h = new Date().getHours();
                var sal = h < 12 ? 'Buenos días' : (h < 19 ? 'Buenas tardes' : 'Buenas noches');
                var el = document.getElementById('thSaludo');
                if (el) el.textContent = '¡' + sal + ', <%= HttpUtility.JavaScriptStringEncode(NombreUsuario) %>!';
            })();

            var DATA = { expedientes: [], contratos: [], biblioteca: [], historial: [], modelo: 'OpenAI' };
            var CHAT_ID_ACTUAL = '';
            var vistaChat = 0;
            var TAB_SEQ = 0;
            var ULTIMO_ITEM_ACTIVO = null;
            var confirmacionThemis = '';

            function leerRespuestaThemis(respuesta) {
                if (respuesta.status === 401 || respuesta.redirected)
                    throw new Error('La sesión puede haber expirado. Recarga la página e inicia sesión.');
                if (!/application\/json/i.test(respuesta.headers.get('Content-Type') || ''))
                    throw new Error('El servidor devolvió una página en lugar de una respuesta de Themis. Código HTTP ' + respuesta.status + '.');
                return respuesta.json();
            }

            function enviarCambio(fd) {
                if (!confirmacionThemis) return Promise.resolve({ success: false, error: 'Recarga la página para habilitar la confirmación.' });
                fd.append('confirmacion', confirmacionThemis);
                return fetch(HANDLER, { method: 'POST', body: fd }).then(leerRespuestaThemis)
                    .catch(function (error) { return { success: false, error: error.message }; });
            }

            function confirmarCambio(fd, titulo, detalle) {
                return Swal.fire({ title: titulo, text: detalle, icon: 'question', showCancelButton: true,
                    confirmButtonText: 'Confirmar operación', cancelButtonText: 'Cancelar' })
                    .then(function (respuesta) {
                        return respuesta.isConfirmed ? enviarCambio(fd) : { success: false, cancelada: true };
                    });
            }

            function esc(s) {
                return String(s || '').replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
            }

            function renderInlineMd(s) {
                return esc(s)
                    .replace(/`([^`]+)`/g, '<code>$1</code>')
                    .replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>')
                    .replace(/\*([^*]+)\*/g, '<em>$1</em>');
            }

            function renderMarkdown(md) {
                var lines = String(md || '').replace(/\r\n/g, '\n').split('\n');
                var html = [], inUl = false, inOl = false, inTbl = false;
                function closeLists() {
                    if (inUl) { html.push('</ul>'); inUl = false; }
                    if (inOl) { html.push('</ol>'); inOl = false; }
                    if (inTbl) { html.push('</tbody></table></div>'); inTbl = false; }
                }
                for (var i = 0; i < lines.length; i++) {
                    var ln = lines[i], tr = ln.trim();
                    if (!tr) { closeLists(); continue; }
                    if (/^\|.+\|$/.test(tr)) {
                        if (inUl) { html.push('</ul>'); inUl = false; }
                        if (inOl) { html.push('</ol>'); inOl = false; }
                        if (/^\|?(\s*:?-{2,}:?\s*\|)+\s*:?-{2,}:?\s*\|?$/.test(tr)) { continue; }
                        var cells = tr.slice(1, -1).split('|').map(function (c) { return renderInlineMd(c.trim()); });
                        if (cells.every(function (c) { return /^:?-{2,}:?$/.test(c.trim()); })) { continue; }
                        if (!inTbl) {
                            html.push('<div class="th-md-tbl-wrap"><table class="th-md-tbl"><thead><tr>' + cells.map(function (c) { return '<th>' + c + '</th>'; }).join('') + '</tr></thead><tbody>');
                            inTbl = true;
                        } else {
                            html.push('<tr>' + cells.map(function (c) { return '<td>' + c + '</td>'; }).join('') + '</tr>');
                        }
                        continue;
                    }
                    if (/^#{1,4}\s+/.test(tr)) {
                        closeLists();
                        var lvl = tr.match(/^(#{1,4})/)[1].length;
                        var tag = lvl <= 2 ? 'h3' : 'h4';
                        html.push('<' + tag + '>' + renderInlineMd(tr.replace(/^#{1,4}\s+/, '')) + '</' + tag + '>');
                        continue;
                    }
                    if (/^[-*•]\s+/.test(tr)) {
                        if (inOl) { html.push('</ol>'); inOl = false; }
                        if (inTbl) { html.push('</tbody></table></div>'); inTbl = false; }
                        if (!inUl) { html.push('<ul>'); inUl = true; }
                        html.push('<li>' + renderInlineMd(tr.replace(/^[-*•]\s+/, '')) + '</li>');
                        continue;
                    }
                    if (/^\d+\.\s+/.test(tr)) {
                        if (inUl) { html.push('</ul>'); inUl = false; }
                        if (inTbl) { html.push('</tbody></table></div>'); inTbl = false; }
                        if (!inOl) { html.push('<ol>'); inOl = true; }
                        html.push('<li>' + renderInlineMd(tr.replace(/^\d+\.\s+/, '')) + '</li>');
                        continue;
                    }
                    closeLists();
                    html.push('<p>' + renderInlineMd(tr) + '</p>');
                }
                closeLists();
                return html.join('');
            }

            // Selectores discretos de modelo (Welcome + Topbar)
            document.querySelectorAll('.th-model-wrap').forEach(function (wrap) {
                var trig = wrap.querySelector('.th-model-trigger');
                var menu = wrap.querySelector('.th-model-menu');
                if (!trig || !menu) return;
                trig.addEventListener('click', function (e) {
                    e.stopPropagation();
                    var open = menu.classList.toggle('open');
                    trig.setAttribute('aria-expanded', open ? 'true' : 'false');
                });
                menu.addEventListener('click', function (e) { e.stopPropagation(); });
            });
            document.addEventListener('click', function () {
                document.querySelectorAll('.th-model-menu.open').forEach(function (m) { m.classList.remove('open'); });
                document.querySelectorAll('.th-model-trigger').forEach(function (t) { t.setAttribute('aria-expanded', 'false'); });
            });

            // Switch PII
            var chkPii = document.getElementById('thChkPii');
            var swPii = document.getElementById('thSwitchPii');
            swPii.addEventListener('click', function () {
                var activo = chkPii.value === '1';
                chkPii.value = activo ? '0' : '1';
                swPii.setAttribute('aria-checked', chkPii.value === '1' ? 'true' : 'false');
            });

            // Buscador en historial por proyecto y conversación
            document.getElementById('thSearchHist').addEventListener('input', function () {
                var q = (this.value || '').trim().toLowerCase();
                document.querySelectorAll('#thHistorial .th-proj-folder').forEach(function (folder) {
                    var pName = (folder.getAttribute('data-proj-search') || '').toLowerCase();
                    var pMatch = q && pName.indexOf(q) !== -1;
                    var visibleItems = 0;
                    folder.querySelectorAll('.th-hist-item').forEach(function (el) {
                        var txt = (el.getAttribute('data-search') || '').toLowerCase();
                        var show = !q || pMatch || txt.indexOf(q) !== -1;
                        el.style.display = show ? '' : 'none';
                        if (show) visibleItems++;
                    });
                    folder.style.display = visibleItems > 0 ? '' : 'none';
                    if (q && visibleItems > 0) folder.classList.remove('collapsed');
                });
            });

            // Selector de modo
            var modoBtn = document.getElementById('thModoBtn');
            var modoMenu = document.getElementById('thModoMenu');
            function setModo(val, label) {
                document.getElementById('thModo').value = val;
                if (!label) {
                    var opt = modoMenu.querySelector('[data-val="' + val + '"]');
                    label = opt ? opt.textContent : val;
                }
                modoBtn.textContent = label + ' ▾';
                modoMenu.classList.remove('open');
                actualizarVisibilidadVersiones();
                if (typeof renderSmartPrompts === 'function') renderSmartPrompts();
            }
            modoBtn.addEventListener('click', function (e) {
                e.stopPropagation();
                modoMenu.classList.toggle('open');
            });
            document.addEventListener('click', function () { modoMenu.classList.remove('open'); });
            modoMenu.querySelectorAll('.th-modo-opt').forEach(function (o) {
                o.addEventListener('click', function () { setModo(o.getAttribute('data-val'), o.textContent); });
            });

            function actualizarVisibilidadVersiones() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var modo = document.getElementById('thModo').value;
                var v1 = document.getElementById('thVersion1');
                var v2 = document.getElementById('thVersion2');
                var comparar = cId > 0 && modo === 'COMPARAR_VERSIONES';
                v1.style.display = cId > 0 ? 'inline-block' : 'none';
                v2.style.display = comparar ? 'inline-block' : 'none';
                if (comparar && v1.value === '0' && v1.options.length > 1) v1.selectedIndex = 1;
                if (comparar && v2.value === '0' && v2.options.length > 2)
                    v2.selectedIndex = v1.selectedIndex === 1 ? 2 : 1;
            }

            // Panel derecho Contexto jurídico (Ref 2)
            function renderContextoDrawer(item) {
                if (item) ULTIMO_ITEM_ACTIVO = item;
                var body = document.getElementById('thCtxDrawerBody');
                if (!body) return;

                var cId = (item && Number(item.contratoId)) || parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = (item && Number(item.expedienteId)) || parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var bId = parseInt(document.getElementById('thBiblioteca').value, 10) || 0;

                var contrato = cId ? (DATA.contratos || []).find(function (x) { return x.id === cId; }) : null;
                var expediente = eId ? (DATA.expedientes || []).find(function (x) { return x.id === eId; }) : null;
                var bib = bId ? (DATA.biblioteca || []).find(function (x) { return x.id === bId; }) : null;

                if (!contrato && !expediente && !bib) {
                    body.innerHTML =
                        '<div class="th-ctx-card">' +
                            '<div style="font-size:13px;color:var(--text-sec);line-height:1.5;">No hay un contrato, expediente o documento fijado en esta conversación.</div>' +
                            '<button type="button" class="th-btn-sec" id="thBtnPickCtxFromDrawer" style="width:100%;justify-content:center;">Seleccionar contexto</button>' +
                        '</div>';
                    var bPick = document.getElementById('thBtnPickCtxFromDrawer');
                    if (bPick) {
                        bPick.addEventListener('click', function () {
                            var ctxBtn = document.getElementById('thBtnCtx');
                            if (ctxBtn && ctxBtn.getAttribute('aria-expanded') !== 'true') ctxBtn.click();
                            var s = document.getElementById('thCtxSearch');
                            if (s) s.focus();
                        });
                    }
                    return;
                }

                var html = '<div class="th-ctx-card">';
                if (contrato) {
                    var ver = (contrato.versiones && contrato.versiones[0]) ? contrato.versiones[0] : null;
                    html +=
                        '<div>' +
                            '<div style="font-size:11.5px;font-weight:700;color:var(--text-sec);margin-bottom:6px;">Contrato identificado</div>' +
                            '<a class="th-ctx-doc-item" href="' + URL_CONTRATOS + '">' +
                                '<span class="th-ctx-doc-ico">' + ICO.doc + '</span>' +
                                '<div style="min-width:0;flex:1;">' +
                                    '<div style="font-size:13px;font-weight:700;color:var(--navy);white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">' + esc(contrato.titulo || contrato.codigo) + '</div>' +
                                    '<div style="font-size:11.5px;color:var(--text-sec);">' + esc(contrato.codigo) + '</div>' +
                                '</div>' +
                                '<span style="color:var(--text-sec);">' + ICO.chevRight + '</span>' +
                            '</a>' +
                        '</div>' +
                        (ver ? '<div class="th-ctx-kv"><span class="th-ctx-k">Versión actual</span><span class="th-pill th-pill-blue">' + esc(ver.numero) + '</span></div>' : '') +
                        '<div class="th-ctx-kv"><span class="th-ctx-k">Estado</span><span class="th-pill th-pill-ok">' + esc(contrato.etapa || 'En análisis') + '</span></div>' +
                        '<div class="th-ctx-kv"><span class="th-ctx-k">Módulo</span><span class="th-ctx-v">Contratos</span></div>';
                } else if (expediente) {
                    html +=
                        '<div>' +
                            '<div style="font-size:11.5px;font-weight:700;color:var(--text-sec);margin-bottom:6px;">Expediente identificado</div>' +
                            '<a class="th-ctx-doc-item" href="' + URL_FICHA + '?id=EXP-' + expediente.id + '">' +
                                '<span class="th-ctx-doc-ico">' + ICO.folder + '</span>' +
                                '<div style="min-width:0;flex:1;">' +
                                    '<div style="font-size:13px;font-weight:700;color:var(--navy);white-space:nowrap;overflow:hidden;text-overflow:ellipsis;">' + esc(expediente.titulo || expediente.codigo) + '</div>' +
                                    '<div style="font-size:11.5px;color:var(--text-sec);">' + esc(expediente.codigo + ' · ' + (expediente.pais || '')) + '</div>' +
                                '</div>' +
                                '<span style="color:var(--text-sec);">' + ICO.chevRight + '</span>' +
                            '</a>' +
                        '</div>' +
                        '<div class="th-ctx-kv"><span class="th-ctx-k">Estado</span><span class="th-pill th-pill-ok">' + esc(expediente.estado || 'Activo') + '</span></div>' +
                        '<div class="th-ctx-kv"><span class="th-ctx-k">Responsable</span><span class="th-ctx-v">' + esc(expediente.responsable || 'Sin asignar') + '</span></div>' +
                        '<div class="th-ctx-kv"><span class="th-ctx-k">Módulo</span><span class="th-ctx-v">Asuntos</span></div>';
                } else if (bib) {
                    html +=
                        '<div>' +
                            '<div style="font-size:11.5px;font-weight:700;color:var(--text-sec);margin-bottom:6px;">Documento de biblioteca</div>' +
                            '<div class="th-ctx-doc-item">' +
                                '<span class="th-ctx-doc-ico">' + ICO.doc + '</span>' +
                                '<div style="min-width:0;flex:1;">' +
                                    '<div style="font-size:13px;font-weight:700;color:var(--navy);">' + esc(bib.titulo) + '</div>' +
                                    '<div style="font-size:11.5px;color:var(--text-sec);">' + esc((bib.pais || '') + ' · ' + (bib.categoria || '')) + '</div>' +
                                '</div>' +
                            '</div>' +
                        '</div>';
                }

                html += '<div class="th-ctx-sep">Vinculación</div>';
                if (expediente) {
                    html += '<div class="th-ctx-link-row"><span class="th-ctx-k">Expediente</span><a href="' + URL_FICHA + '?id=' + expediente.id + '">' + esc(expediente.codigo) + ' ' + ICO.extLink + '</a></div>';
                }
                if (contrato) {
                    var cntVer = (contrato.versiones && contrato.versiones.length) || 0;
                    html += '<div class="th-ctx-link-row"><span class="th-ctx-k">Versiones</span><a href="' + URL_CONTRATOS + '">' + cntVer + ' archivo(s) ' + ICO.extLink + '</a></div>';
                }
                var objPriv = contrato || expediente;
                if (objPriv) {
                    html += '<div class="th-ctx-kv"><span class="th-ctx-k">Uso de IA</span><span class="th-pill ' + (objPriv.iaHabilitada ? 'th-pill-ok' : 'th-pill-red') + '">' + (objPriv.iaHabilitada ? 'Autorizado' : 'Bloqueado') + '</span></div>';
                }
                html += '</div>';
                body.innerHTML = html;
            }

            function actualizarPrivacidadUI() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var btn = document.getElementById('thPrivBtn');
                var lbl = document.querySelector('#thPrivRow span');
                var obj = cId ? DATA.contratos.find(function (x) { return x.id === cId; }) : (eId ? DATA.expedientes.find(function (x) { return x.id === eId; }) : null);
                renderContextoDrawer(ULTIMO_ITEM_ACTIVO);
                if (typeof renderSmartPrompts === 'function') renderSmartPrompts();
                if (!obj) {
                    lbl.textContent = 'Privacidad (General)';
                    btn.textContent = 'Permitido';
                    btn.className = 'th-priv-pill th-priv-ok';
                    btn.onclick = null;
                    return;
                }
                lbl.textContent = cId ? 'Privacidad (Contrato)' : 'Privacidad (Expediente)';
                btn.textContent = obj.iaHabilitada ? 'Permitido' : 'Bloqueado';
                btn.className = 'th-priv-pill ' + (obj.iaHabilitada ? 'th-priv-ok' : 'th-priv-lock');
                btn.onclick = function () {
                    var fd = new FormData();
                    fd.append('op', 'toggle_privacidad');
                    fd.append('tipo', cId ? 'CONTRATO' : 'EXPEDIENTE');
                    fd.append('id', cId || eId);
                    fd.append('habilitada', obj.iaHabilitada ? '0' : '1');
                    confirmarCambio(fd, obj.iaHabilitada ? '¿Bloquear el uso de IA?' : '¿Permitir el uso de IA?', obj.codigo)
                        .then(function (res) {
                            if (res.success) {
                                obj.iaHabilitada = res.habilitada;
                                actualizarPrivacidadUI();
                            } else if (!res.cancelada) Swal.fire('Atención', res.error, 'warning');
                        });
                };
            }

            document.getElementById('thExpediente').addEventListener('change', actualizarPrivacidadUI);
            document.getElementById('thBiblioteca').addEventListener('change', function () { renderContextoDrawer(ULTIMO_ITEM_ACTIVO); });
            document.getElementById('thContrato').addEventListener('change', function () {
                var cId = parseInt(this.value, 10) || 0;
                var v1 = document.getElementById('thVersion1');
                var v2 = document.getElementById('thVersion2');
                v1.innerHTML = '<option value="0">Última versión</option>';
                v2.innerHTML = '<option value="0">Comparar vs...</option>';
                var ctr = DATA.contratos.find(function (x) { return x.id === cId; });
                if (ctr && ctr.versiones) {
                    ctr.versiones.forEach(function (v) {
                        var opt = '<option value="' + v.versionId + '">' + esc(v.numero + ' · ' + v.archivo) + '</option>';
                        v1.insertAdjacentHTML('beforeend', opt);
                        v2.insertAdjacentHTML('beforeend', opt);
                    });
                }
                actualizarVisibilidadVersiones();
                actualizarPrivacidadUI();
            });

            function limpiarSeleccion() {
                ['thExpediente', 'thContrato', 'thBiblioteca'].forEach(function (id) {
                    var selector = document.getElementById(id);
                    selector.value = '0';
                    selector.dispatchEvent(new Event('change', { bubbles: true }));
                });
                var archivo = document.getElementById('thArchivo');
                archivo.value = '';
                ARCHIVOS_ADJUNTOS = [];
                renderChipsArchivos();
                if (typeof renderSmartPrompts === 'function') renderSmartPrompts();
                var btnEnv = document.getElementById('thBtnEnviar');
                if (btnEnv) btnEnv.disabled = false;
                var contexto = document.getElementById('thBtnCtx');
                if (contexto.getAttribute('aria-expanded') === 'true') contexto.click();
            }

            function resetearAHome() {
                vistaChat++;
                CHAT_ID_ACTUAL = '';
                ULTIMO_ITEM_ACTIVO = null;
                limpiarSeleccion();
                setModo('REVISAR_CONTRATO');
                var main = document.getElementById('thMain');
                main.classList.remove('is-reviewing');
                main.classList.add('is-home');
                document.getElementById('thWelcome').style.display = 'flex';
                document.getElementById('thThread').style.display = 'none';
                document.getElementById('thThread').innerHTML = '';
                document.getElementById('thRoot').classList.add('ctx-hidden');
                document.getElementById('thBtnCtxDrawer').setAttribute('aria-expanded', 'false');
                cerrarHistorial();
                renderHistorial();
                renderContextoDrawer(null);
                var p = document.getElementById('thPrompt');
                p.value = '';
                p.placeholder = 'Escribe aquí tu mensaje o consulta...';
                p.focus();
            }

            document.getElementById('thBtnNew').addEventListener('click', resetearAHome);
            document.getElementById('thBtnNewInline').addEventListener('click', resetearAHome);

            document.getElementById('thBtnCtx').addEventListener('click', function () {
                var panel = document.getElementById('thCtxPanel');
                var show = (panel.style.display === 'none' || !panel.style.display);
                panel.style.display = show ? 'flex' : 'none';
                this.setAttribute('aria-expanded', show ? 'true' : 'false');
            });

            // Toggle Contexto jurídico drawer
            var btnCtxDrawer = document.getElementById('thBtnCtxDrawer');
            var btnCloseCtxDrawer = document.getElementById('thBtnCloseCtxDrawer');
            function toggleCtxDrawer(forceOpen) {
                var root = document.getElementById('thRoot');
                var isHidden = typeof forceOpen === 'boolean' ? !forceOpen : root.classList.toggle('ctx-hidden');
                if (typeof forceOpen === 'boolean') {
                    root.classList.toggle('ctx-hidden', isHidden);
                }
                btnCtxDrawer.setAttribute('aria-expanded', String(!isHidden));
            }
            btnCtxDrawer.addEventListener('click', function () { toggleCtxDrawer(); });
            btnCloseCtxDrawer.addEventListener('click', function () { toggleCtxDrawer(false); });

            function obtenerDetalleContextoActual() {
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var bId = parseInt(document.getElementById('thBiblioteca').value, 10) || 0;
                var modo = document.getElementById('thModo').value || 'REVISAR_CONTRATO';
                var modoTit = etiquetaModo(modo);

                if (eId > 0) {
                    var exp = (DATA.expedientes || []).find(function (x) { return Number(x.id) === eId; });
                    var nomE = exp ? ((exp.codigo ? exp.codigo + ' · ' : '') + (exp.titulo || 'Expediente')) : ('Expediente #' + eId);
                    return {
                        tipo: 'EXP',
                        nombre: nomE,
                        etiqueta: modoTit + ': ' + nomE,
                        instruccion: 'Realiza un análisis jurídico completo (' + modoTit + ') del expediente ' + nomE + ': resume situación actual, últimos avances de bitácora, tareas pendientes, plazos próximos, riesgos procesales o contractuales y recomienda los siguientes pasos concretos.'
                    };
                }
                if (cId > 0) {
                    var ctr = (DATA.contratos || []).find(function (x) { return Number(x.id) === cId; });
                    var nomC = ctr ? ((ctr.codigo ? ctr.codigo + ' · ' : '') + (ctr.titulo || 'Contrato')) : ('Contrato #' + cId);
                    return {
                        tipo: 'CTR',
                        nombre: nomC,
                        etiqueta: modoTit + ': ' + nomC,
                        instruccion: 'Realiza una revisión jurídica integral (' + modoTit + ') del contrato ' + nomC + ': identifica riesgos legales y económicos, cláusulas críticas o faltantes, obligaciones y fechas clave de vigencia/renovación con citas verificables.'
                    };
                }
                if (bId > 0) {
                    var bib = (DATA.biblioteca || []).find(function (x) { return Number(x.id) === bId; });
                    var nomB = bib ? (bib.titulo || 'Documento de biblioteca') : ('Documento #' + bId);
                    return {
                        tipo: 'BIB',
                        nombre: nomB,
                        etiqueta: modoTit + ': ' + nomB,
                        instruccion: 'Analiza el documento normativo/modelo "' + nomB + '": resume alcance, criterios aplicables, vigencia y puntos clave para su uso en la firma.'
                    };
                }
                if (ARCHIVOS_ADJUNTOS.length) {
                    var nAdj = ARCHIVOS_ADJUNTOS.map(function (x) { return x.name; }).join(', ');
                    return {
                        tipo: 'FILE',
                        nombre: nAdj,
                        etiqueta: 'Analizar archivo(s): ' + nAdj,
                        instruccion: 'Analiza integralmente los archivos adjuntos (' + nAdj + '): extrae resumen ejecutivo, partes involucradas, riesgos, obligaciones y fechas clave con respaldo en el texto.'
                    };
                }
                return { tipo: 'GEN', nombre: '', etiqueta: modoTit, instruccion: modoTit };
            }

            function renderSmartPrompts() {
                var box = document.getElementById('thSmartPrompts');
                if (!box) return;
                var info = obtenerDetalleContextoActual();
                if (info.tipo === 'GEN') {
                    box.style.display = 'none';
                    box.innerHTML = '';
                    return;
                }
                var chips = [];
                if (info.tipo === 'EXP') {
                    chips = [
                        { lbl: '📋 Resumen ejecutivo y riesgos', txt: 'Resume el estado actual del expediente ' + info.nombre + ', riesgos clave, documentos pendientes y siguientes pasos.' },
                        { lbl: '📅 Próximos plazos y tareas', txt: 'Lista todos los plazos, audiencias, vencimientos y tareas pendientes del expediente ' + info.nombre + ' con fechas.' },
                        { lbl: '✉️ Borrador para el cliente', txt: 'Redacta un borrador de correo formal y claro para informar al cliente el estado actual del expediente ' + info.nombre + ' (sin notas internas).' }
                    ];
                } else if (info.tipo === 'CTR') {
                    chips = [
                        { lbl: '🔍 Riesgos y cláusulas críticas', txt: 'Revisa el contrato ' + info.nombre + ' y señala riesgos legales, penalidades, jurisdicción y cláusulas faltantes o desfavorables.' },
                        { lbl: '📅 Obligaciones y vencimientos', txt: 'Extrae todas las fechas, plazos de vigencia, preaviso, renovación y obligaciones del contrato ' + info.nombre + '.' },
                        { lbl: '⚖️ Resumen ejecutivo', txt: 'Haz un resumen ejecutivo del contrato ' + info.nombre + ' con objeto, partes, montos/moneda, garantías y estado actual.' }
                    ];
                } else if (info.tipo === 'BIB') {
                    chips = [
                        { lbl: '📘 Puntos clave y aplicación', txt: 'Resume los puntos clave, vigencia y aplicación práctica de "' + info.nombre + '".' },
                        { lbl: '✍️ Redactar borrador base', txt: 'Prepara un borrador jurídico estructurado tomando como base "' + info.nombre + '".' }
                    ];
                } else if (info.tipo === 'FILE') {
                    chips = [
                        { lbl: '🔍 Analizar riesgos y plazos', txt: 'Analiza el contenido de los archivos adjuntos, identifica riesgos, partes, montos y fechas o plazos clave.' },
                        { lbl: '📋 Resumen ejecutivo', txt: 'Genera un resumen ejecutivo claro y estructurado de los archivos adjuntos.' }
                    ];
                }
                box.style.display = 'flex';
                box.innerHTML = chips.map(function (c, i) {
                    return '<button type="button" class="th-smart-chip" data-sidx="' + i + '">' + esc(c.lbl) + '</button>';
                }).join('');
                box.querySelectorAll('.th-smart-chip').forEach(function (btnC) {
                    btnC.addEventListener('click', function () {
                        var ch = chips[parseInt(btnC.getAttribute('data-sidx'), 10)];
                        var inp = document.getElementById('thPrompt');
                        if (ch && inp) {
                            inp.value = ch.txt;
                            inp.focus();
                        }
                    });
                });
            }

            var ARCHIVOS_ADJUNTOS = [];
            var EXTS_BLOQUEADAS = { iso:1, exe:1, bat:1, cmd:1, msi:1, dll:1, ps1:1, sh:1, vbs:1, js:1, scr:1, dmg:1, img:1, bin:1, sys:1, com:1, jar:1, apk:1, '7z':1, rar:1 };

            function renderChipsArchivos() {
                var chip = document.getElementById('thFileChip');
                if (!ARCHIVOS_ADJUNTOS.length) {
                    chip.style.display = 'none';
                    chip.innerHTML = '';
                    if (typeof renderSmartPrompts === 'function') renderSmartPrompts();
                    return;
                }
                chip.style.display = 'flex';
                chip.style.flexWrap = 'wrap';
                chip.style.gap = '6px';
                chip.innerHTML = ARCHIVOS_ADJUNTOS.map(function (f, idx) {
                    var ext = (f.name.split('.').pop() || 'DOC').toUpperCase();
                    return '<span style="display:inline-flex;align-items:center;gap:6px;background:var(--surface-alt);border:1px solid var(--border);border-radius:10px;padding:4px 9px;font-size:12px;font-weight:600;color:var(--text);">' +
                        '<span style="background:var(--navy);color:#fff;font-size:10px;font-weight:700;padding:2px 6px;border-radius:5px;">' + esc(ext) + '</span>' +
                        '<span>' + esc(f.name) + '</span>' +
                        '<button type="button" class="th-rm-file" data-idx="' + idx + '" style="border:none;background:transparent;color:var(--red-fg);font-weight:700;padding:0 2px;cursor:pointer;" title="Quitar archivo">' + ICO.trash + '</button>' +
                    '</span>';
                }).join('');
                chip.querySelectorAll('.th-rm-file').forEach(function (b) {
                    b.onclick = function () {
                        var i = parseInt(b.getAttribute('data-idx'), 10);
                        ARCHIVOS_ADJUNTOS.splice(i, 1);
                        renderChipsArchivos();
                    };
                });
                if (typeof renderSmartPrompts === 'function') renderSmartPrompts();
            }

            function agregarArchivosAdjuntos(fileList) {
                if (!fileList || !fileList.length) return;
                var rechazados = [];
                for (var i = 0; i < fileList.length; i++) {
                    var f = fileList[i];
                    var ext = (f.name.split('.').pop() || '').toLowerCase();
                    if (EXTS_BLOQUEADAS[ext]) {
                        rechazados.push(f.name);
                        continue;
                    }
                    var yaExiste = ARCHIVOS_ADJUNTOS.some(function (x) { return x.name === f.name && x.size === f.size; });
                    if (!yaExiste) ARCHIVOS_ADJUNTOS.push(f);
                }
                renderChipsArchivos();
                if (rechazados.length) {
                    Swal.fire('Archivo no permitido', 'Por seguridad no se permiten archivos ejecutables o de imagen de disco: ' + rechazados.join(', '), 'warning');
                }
            }

            document.getElementById('thBtnAttach').addEventListener('click', function () {
                document.getElementById('thArchivo').click();
            });
            (function () {
                var btnMic = document.getElementById('thBtnMic');
                var SR = window.SpeechRecognition || window.webkitSpeechRecognition;
                if (!btnMic) return;
                var rec = null, grabando = false, baseTxt = '';
                btnMic.addEventListener('click', function () {
                    if (!SR) {
                        Swal.fire('Dictado no disponible', 'Tu navegador no soporta dictado por voz. Usa Chrome o Edge.', 'info');
                        return;
                    }
                    if (grabando && rec) {
                        try { rec.stop(); } catch (e) { }
                        return;
                    }
                    var inp = document.getElementById('thPrompt');
                    baseTxt = (inp ? inp.value : '').trim();
                    if (baseTxt) baseTxt += ' ';
                    var selLang = document.getElementById('thMicLang');
                    rec = new SR();
                    rec.lang = (selLang && selLang.value) ? selLang.value : 'es-EC';
                    rec.continuous = true;
                    rec.interimResults = true;
                    rec.onstart = function () {
                        grabando = true;
                        btnMic.style.color = '#DC2626';
                        btnMic.style.background = '#FEE2E2';
                        btnMic.title = 'Detener dictado';
                    };
                    rec.onresult = function (ev) {
                        var fin = '', inter = '';
                        for (var i = 0; i < ev.results.length; i++) {
                            var tx = ev.results[i][0].transcript;
                            if (ev.results[i].isFinal) fin += tx;
                            else inter += tx;
                        }
                        if (inp) {
                            inp.value = baseTxt + fin + inter;
                            inp.style.height = 'auto';
                            inp.style.height = Math.min(180, inp.scrollHeight) + 'px';
                        }
                    };
                    rec.onerror = function () { grabando = false; btnMic.style.color = ''; btnMic.style.background = ''; };
                    rec.onend = function () {
                        grabando = false;
                        btnMic.style.color = '';
                        btnMic.style.background = '';
                        btnMic.title = 'Dictar por voz (notas de audiencia o tareas)';
                    };
                    try { rec.start(); } catch (e) { }
                });
            })();
            document.getElementById('thArchivo').addEventListener('change', function () {
                if (this.files && this.files.length > 0) {
                    agregarArchivosAdjuntos(this.files);
                    this.value = '';
                }
            });

            // Drag & Drop de múltiples archivos (PDF, Word, Excel, texto, imágenes) directo al chat
            var composerBox = document.querySelector('.th-composer');
            if (composerBox) {
                ['dragenter', 'dragover'].forEach(function (evName) {
                    composerBox.addEventListener(evName, function (e) {
                        e.preventDefault();
                        e.stopPropagation();
                        composerBox.classList.add('is-drag');
                    });
                });
                ['dragleave', 'drop'].forEach(function (evName) {
                    composerBox.addEventListener(evName, function (e) {
                        e.preventDefault();
                        e.stopPropagation();
                        if (evName === 'dragleave' && composerBox.contains(e.relatedTarget)) return;
                        composerBox.classList.remove('is-drag');
                    });
                });
                composerBox.addEventListener('drop', function (e) {
                    var files = e.dataTransfer && e.dataTransfer.files;
                    if (!files || !files.length) return;
                    agregarArchivosAdjuntos(files);
                    var p = document.getElementById('thPrompt');
                    if (p) p.focus();
                });
                composerBox.addEventListener('paste', function (e) {
                    var cd = e.clipboardData || window.clipboardData;
                    if (!cd) return;
                    var imgs = [];
                    if (cd.items && cd.items.length) {
                        for (var i = 0; i < cd.items.length; i++) {
                            var it = cd.items[i];
                            if (it.kind === 'file' && it.type && it.type.indexOf('image/') === 0) {
                                var f = it.getAsFile();
                                if (f) {
                                    var ext = (it.type.split('/')[1] || 'png').replace('jpeg', 'jpg');
                                    var nom = (f.name && f.name !== 'image.png') ? f.name : ('captura_' + Date.now() + '.' + ext);
                                    try { imgs.push(new File([f], nom, { type: f.type })); }
                                    catch (err) { imgs.push(f); }
                                }
                            }
                        }
                    } else if (cd.files && cd.files.length) {
                        for (var j = 0; j < cd.files.length; j++) {
                            if ((cd.files[j].type || '').indexOf('image/') === 0) imgs.push(cd.files[j]);
                        }
                    }
                    if (imgs.length) {
                        e.preventDefault();
                        agregarArchivosAdjuntos(imgs);
                    }
                });
            }

            var estadoCatalogo = {};
            function cargarSeccion(seccion, aplicar) {
                if (estadoCatalogo[seccion] === 'cargando') return;
                estadoCatalogo[seccion] = 'cargando';
                fetch(HANDLER + '?op=catalogos&seccion=' + seccion, { cache: 'no-store' })
                    .then(leerRespuestaThemis)
                    .then(function (res) {
                        if (!res || !res.success) throw new Error((res && res.error) || 'No se pudo cargar el catálogo.');
                        aplicar(res);
                        estadoCatalogo[seccion] = 'listo';
                    })
                    .catch(function (error) {
                        estadoCatalogo[seccion] = error.message || 'No se pudo cargar el catálogo.';
                        if (seccion === 'historial') document.getElementById('thHistorial').textContent = estadoCatalogo[seccion];
                    })
                    .then(function () { document.dispatchEvent(new Event('themis-catalogo')); });
            }

            function cargarOpciones(seccion) {
                var campos = { contratos: ['thContrato', 'Sin contrato'], expedientes: ['thExpediente', 'Sin expediente'], biblioteca: ['thBiblioteca', 'Biblioteca general'] };
                cargarSeccion(seccion, function (res) {
                    var selector = document.getElementById(campos[seccion][0]);
                    DATA[seccion] = res.registros || [];
                    selector.options.length = 0;
                    selector.add(new Option(campos[seccion][1], '0'));
                    DATA[seccion].forEach(function (registro) {
                        var etiqueta = seccion === 'biblioteca' ? '[' + registro.pais + '] ' + registro.titulo : registro.codigo + ' · ' + registro.titulo;
                        selector.add(new Option(etiqueta, registro.id));
                    });
                });
            }

            function cargarCatalogos() {
                ['contratos', 'expedientes', 'biblioteca'].forEach(cargarOpciones);
                cargarSeccion('configuracion', function (res) {
                    confirmacionThemis = res.confirmacion || '';
                    DATA.modelo = res.modelo || 'OpenAI';
                    ['#thModelSub', '.th-model-sub-w', '#thModelPill'].forEach(function (selector) {
                        var etiqueta = document.querySelector(selector);
                        if (etiqueta) etiqueta.textContent = DATA.modelo;
                    });
                    document.getElementById('thAlertKey').style.display = res.apiKeyConfigurada ? 'none' : 'block';
                });
                cargarSeccion('historial', function (res) {
                    DATA.historial = res.registros || [];
                    renderHistorial();
                    var cidParam = new URLSearchParams(window.location.search || '').get('chatId');
                    if (cidParam) mostrarConversacion(cidParam);
                });
            }

            function etiquetaModo(m) {
                var map = {
                    REVISAR_CONTRATO: 'Revisión de contrato',
                    COMPARAR_VERSIONES: 'Comparación',
                    EXTRAER_FECHAS: 'Fechas y oblig.',
                    RESUMIR: 'Expediente',
                    BORRADOR_BIBLIOTECA: 'Borrador legal',
                    CHAT_CONVERSACIONAL: 'Consulta general'
                };
                return map[m] || m;
            }

            var PROYECTOS_ABIERTOS = {};
            var CHATS_PROCESANDO = {};
            var CHATS_NO_LEIDOS = {};
            function leerNombresProyectos() {
                try { return JSON.parse(localStorage.getItem('themis_proj_names') || '{}') || {}; } catch (e) { return {}; }
            }
            function guardarNombreProyecto(key, nombre) {
                try {
                    var m = leerNombresProyectos();
                    m[key] = nombre;
                    localStorage.setItem('themis_proj_names', JSON.stringify(m));
                } catch (e) { }
            }
            function resolverProyectoDeItem(h) {
                var eId = Number(h && h.expedienteId) || 0;
                var cId = Number(h && h.contratoId) || 0;
                var custom = leerNombresProyectos();
                if (eId > 0) {
                    var kE = 'EXP_' + eId;
                    var exp = (DATA.expedientes || []).find(function (x) { return Number(x.id) === eId; });
                    var nomE = custom[kE] || (exp ? ((exp.codigo ? exp.codigo + ' · ' : '') + (exp.titulo || 'Expediente')) : ('Expediente #' + eId));
                    return { key: kE, nombre: nomE, tipo: 'EXP', id: eId };
                }
                if (cId > 0) {
                    var kC = 'CTR_' + cId;
                    var ctr = (DATA.contratos || []).find(function (x) { return Number(x.id) === cId; });
                    var nomC = custom[kC] || (ctr ? ((ctr.codigo ? ctr.codigo + ' · ' : '') + (ctr.titulo || 'Contrato')) : ('Contrato #' + cId));
                    return { key: kC, nombre: nomC, tipo: 'CTR', id: cId };
                }
                return { key: 'GEN', nombre: custom['GEN'] || 'Consultas generales', tipo: 'GEN', id: 0 };
            }

            function renderHistorial() {
                var wrap = document.getElementById('thHistorial');
                var list = DATA.historial || [];
                if (!list.length) {
                    wrap.innerHTML = '<div style="font-size:12.5px;color:var(--text-sec);padding:6px;">Sin consultas aún.</div>';
                    return;
                }
                var grupos = [];
                var mapa = {};
                list.forEach(function (h) {
                    var cid = h.chatId || ('msg_' + h.analisisId);
                    if (!mapa[cid]) {
                        mapa[cid] = { chatId: cid, items: [], ultimo: h };
                        grupos.push(mapa[cid]);
                    }
                    mapa[cid].items.push(h);
                });

                var proyectos = [];
                var mapaProj = {};
                grupos.forEach(function (g) {
                    var hRef = g.items.find(function (x) { return Number(x.expedienteId) > 0 || Number(x.contratoId) > 0; }) || g.ultimo;
                    var p = resolverProyectoDeItem(hRef);
                    if (!mapaProj[p.key]) {
                        mapaProj[p.key] = { key: p.key, nombre: p.nombre, tipo: p.tipo, id: p.id, chats: [] };
                        proyectos.push(mapaProj[p.key]);
                    }
                    mapaProj[p.key].chats.push(g);
                });

                var icoFolder = '<svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M4 20h16a2 2 0 0 0 2-2V8a2 2 0 0 0-2-2h-7.93a2 2 0 0 1-1.66-.9l-.82-1.2A2 2 0 0 0 7.93 3H4a2 2 0 0 0-2 2v13c0 1.1.9 2 2 2Z"/></svg>';
                var icoChev = '<svg class="th-proj-chev" width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" aria-hidden="true"><path d="m6 9 6 6 6-6"/></svg>';
                var icoPlus = '<svg width="13" height="13" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.3" aria-hidden="true"><path d="M12 5v14M5 12h14"/></svg>';

                var html = '<div class="th-hist-group">Proyectos y consultas</div>';
                html += proyectos.map(function (proj, idx) {
                    var contieneActivo = CHAT_ID_ACTUAL && proj.chats.some(function (c) { return c.chatId === CHAT_ID_ACTUAL; });
                    if (typeof PROYECTOS_ABIERTOS[proj.key] === 'undefined') {
                        PROYECTOS_ABIERTOS[proj.key] = (idx === 0 || contieneActivo);
                    } else if (contieneActivo) {
                        PROYECTOS_ABIERTOS[proj.key] = true;
                    }
                    var colCls = PROYECTOS_ABIERTOS[proj.key] ? '' : ' collapsed';
                    var chatsHtml = proj.chats.map(function (g) {
                        var h = g.ultimo;
                        var tituloMostrar = (h.tituloContexto && h.tituloContexto !== 'Consulta Themis IA')
                            ? h.tituloContexto
                            : (g.items[g.items.length - 1].prompt || h.tituloContexto || h.modo);
                        var actCls = (CHAT_ID_ACTUAL && CHAT_ID_ACTUAL === g.chatId) ? ' active' : '';
                        var horaCorta = (h.fechaCreacion || '').split(' ').pop() || h.fechaCreacion;
                        var modoLbl = etiquetaModo(h.modo);
                        var dotChat = CHATS_PROCESANDO[g.chatId]
                            ? '<span class="th-dot-proc" title="Analizando en segundo plano..."></span>'
                            : (CHATS_NO_LEIDOS[g.chatId] ? '<span class="th-dot-unread" title="Respuesta lista"></span>' : '');
                        return '<div class="th-hist-item' + actCls + '" data-cid="' + esc(g.chatId) + '" data-search="' + esc(tituloMostrar + ' ' + modoLbl) + '">' +
                            dotChat +
                            '<div class="th-hist-txt">' +
                                '<div class="th-hist-title" title="' + esc(tituloMostrar) + '">' + esc(tituloMostrar) + '</div>' +
                                '<div class="th-hist-meta">' + esc(horaCorta) + ' · ' + esc(modoLbl) + '</div>' +
                            '</div>' +
                            '<div class="th-hist-acts">' +
                                '<button type="button" class="th-hist-act ren" data-cid="' + esc(g.chatId) + '" data-tit="' + esc(tituloMostrar) + '" aria-label="Renombrar consulta" title="Renombrar">' + ICO.edit + '</button>' +
                                '<button type="button" class="th-hist-act del" data-cid="' + esc(g.chatId) + '" aria-label="Eliminar consulta" title="Eliminar">' + ICO.trash + '</button>' +
                            '</div>' +
                        '</div>';
                    }).join('');

                    var addBtn = proj.id > 0
                        ? '<button type="button" class="th-proj-add" data-ptipo="' + esc(proj.tipo) + '" data-pid="' + proj.id + '" title="Nueva consulta en este proyecto" aria-label="Nueva consulta en este proyecto">' + icoPlus + '</button>'
                        : '';
                    var projActs = '<span class="th-proj-acts">' +
                        addBtn +
                        '<button type="button" class="th-proj-act ren" data-pkey="' + esc(proj.key) + '" data-pnom="' + esc(proj.nombre) + '" title="Renombrar proyecto" aria-label="Renombrar proyecto">' + ICO.edit + '</button>' +
                        '<button type="button" class="th-proj-act del" data-pkey="' + esc(proj.key) + '" data-pnom="' + esc(proj.nombre) + '" title="Eliminar consultas del proyecto" aria-label="Eliminar consultas del proyecto">' + ICO.trash + '</button>' +
                    '</span>';

                    var projProc = proj.chats.some(function (c) { return CHATS_PROCESANDO[c.chatId]; });
                    var projUnread = proj.chats.some(function (c) { return CHATS_NO_LEIDOS[c.chatId]; });
                    var dotProj = projProc
                        ? '<span class="th-dot-proc" title="Procesando..."></span>'
                        : (projUnread ? '<span class="th-dot-unread" title="Respuesta lista"></span>' : '');

                    return '<div class="th-proj-folder' + colCls + '" data-pkey="' + esc(proj.key) + '" data-proj-search="' + esc(proj.nombre) + '">' +
                        '<div class="th-proj-head" title="' + esc(proj.nombre) + '">' +
                            icoChev +
                            '<span class="th-proj-ico">' + icoFolder + '</span>' +
                            '<span class="th-proj-name">' + esc(proj.nombre) + '</span>' +
                            dotProj +
                            '<span class="th-proj-count">' + proj.chats.length + '</span>' +
                            projActs +
                        '</div>' +
                        '<div class="th-proj-items">' + chatsHtml + '</div>' +
                    '</div>';
                }).join('');
                wrap.innerHTML = html;

                wrap.querySelectorAll('.th-proj-head').forEach(function (head) {
                    head.addEventListener('click', function (ev) {
                        if (ev.target && ev.target.closest && ev.target.closest('.th-proj-acts')) return;
                        var folder = head.closest('.th-proj-folder');
                        if (!folder) return;
                        var pkey = folder.getAttribute('data-pkey');
                        var estaCerrado = folder.classList.toggle('collapsed');
                        PROYECTOS_ABIERTOS[pkey] = !estaCerrado;
                    });
                });

                wrap.querySelectorAll('.th-proj-act.ren').forEach(function (btnPR) {
                    btnPR.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var pkey = btnPR.getAttribute('data-pkey');
                        var pnom = btnPR.getAttribute('data-pnom') || '';
                        Swal.fire({
                            title: 'Renombrar carpeta de proyecto',
                            input: 'text',
                            inputValue: pnom,
                            showCancelButton: true,
                            confirmButtonText: 'Guardar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !(ans.value || '').trim()) return;
                            guardarNombreProyecto(pkey, ans.value.trim());
                            renderHistorial();
                        });
                    });
                });

                wrap.querySelectorAll('.th-proj-act.del').forEach(function (btnPD) {
                    btnPD.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var pkey = btnPD.getAttribute('data-pkey');
                        var pnom = btnPD.getAttribute('data-pnom') || '';
                        var projObj = proyectos.find(function (x) { return x.key === pkey; });
                        if (!projObj || !projObj.chats.length) return;
                        Swal.fire({
                            title: '¿Eliminar consultas de este proyecto?',
                            text: 'Se eliminarán ' + projObj.chats.length + ' conversación(es) de Themis IA en "' + pnom + '". El expediente o contrato no se verá afectado.',
                            icon: 'warning',
                            showCancelButton: true,
                            confirmButtonColor: '#B91C1C',
                            confirmButtonText: 'Sí, eliminar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed) return;
                            var cids = projObj.chats.map(function (c) { return c.chatId; });
                            Promise.all(cids.map(function (cid) {
                                var fd = new FormData();
                                fd.append('op', 'eliminar_chat');
                                fd.append('chatId', cid);
                                return enviarCambio(fd);
                            })).then(function () {
                                DATA.historial = (DATA.historial || []).filter(function (x) {
                                    var cid = x.chatId || ('msg_' + x.analisisId);
                                    return cids.indexOf(cid) === -1;
                                });
                                if (CHAT_ID_ACTUAL && cids.indexOf(CHAT_ID_ACTUAL) !== -1) resetearAHome();
                                renderHistorial();
                            });
                        });
                    });
                });

                wrap.querySelectorAll('.th-proj-add').forEach(function (btnAdd) {
                    btnAdd.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var tipo = btnAdd.getAttribute('data-ptipo');
                        var pid = btnAdd.getAttribute('data-pid');
                        resetearAHome();
                        if (tipo === 'EXP') {
                            var selE = document.getElementById('thExpediente');
                            if (selE) selE.value = pid;
                        } else if (tipo === 'CTR') {
                            var selC = document.getElementById('thContrato');
                            if (selC) selC.value = pid;
                        }
                        actualizarPrivacidadUI();
                        actualizarVisibilidadVersiones();
                        var inpP = document.getElementById('thPrompt');
                        if (inpP) inpP.focus();
                    });
                });

                wrap.querySelectorAll('.th-hist-item').forEach(function (el) {
                    el.addEventListener('click', function (ev) {
                        if (ev.target && ev.target.closest && ev.target.closest('.th-hist-act')) return;
                        mostrarConversacion(el.getAttribute('data-cid'));
                        renderHistorial();
                    });
                });

                wrap.querySelectorAll('.th-hist-act.ren').forEach(function (btnR) {
                    btnR.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var cid = btnR.getAttribute('data-cid');
                        var titActual = btnR.getAttribute('data-tit') || '';
                        Swal.fire({
                            title: 'Renombrar conversación',
                            input: 'text',
                            inputValue: titActual,
                            showCancelButton: true,
                            confirmButtonText: 'Guardar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !(ans.value || '').trim()) return;
                            var fd = new FormData();
                            fd.append('op', 'renombrar_chat');
                            fd.append('chatId', cid);
                            fd.append('titulo', ans.value.trim());
                            enviarCambio(fd)
                                .then(function (res) {
                                    if (!res.success) return;
                                    (DATA.historial || []).forEach(function (x) {
                                        if ((x.chatId || ('msg_' + x.analisisId)) === cid) x.tituloContexto = res.titulo;
                                    });
                                    renderHistorial();
                                });
                        });
                    });
                });

                wrap.querySelectorAll('.th-hist-act.del').forEach(function (btnD) {
                    btnD.addEventListener('click', function (ev) {
                        ev.stopPropagation();
                        var cid = btnD.getAttribute('data-cid');
                        Swal.fire({
                            title: '¿Eliminar conversación?',
                            text: 'Se borrará este historial de consultas en Themis IA.',
                            icon: 'warning',
                            showCancelButton: true,
                            confirmButtonColor: '#B91C1C',
                            confirmButtonText: 'Sí, eliminar',
                            cancelButtonText: 'Cancelar'
                        }).then(function (ans) {
                            if (!ans.isConfirmed) return;
                            var fd = new FormData();
                            fd.append('op', 'eliminar_chat');
                            fd.append('chatId', cid);
                            enviarCambio(fd)
                                .then(function (res) {
                                    if (!res.success) return;
                                    DATA.historial = (DATA.historial || []).filter(function (x) {
                                        return (x.chatId || ('msg_' + x.analisisId)) !== cid;
                                    });
                                    if (CHAT_ID_ACTUAL === cid) resetearAHome();
                                    renderHistorial();
                                });
                        });
                    });
                });
            }

            // Flujo visual de revisión contractual (Ref 3)
            function abrirVistaRevision(item, wrapNode) {
                var r = item.resultado || {};
                if (typeof r === 'string') { try { r = JSON.parse(r); } catch (e) { r = { resumenEjecutivo: r }; } }
                if (r.requiereRevision !== true && item.estadoRevision !== 'APROBADO_ABOGADA') return;
                var diffs = r.diferenciasVersiones || [];
                var borrador = (r.borradorSugerido || '').trim();
                var contrato = (DATA.contratos || []).find(function (x) { return x.id === Number(item.contratoId); });
                var expediente = (DATA.expedientes || []).find(function (x) { return x.id === Number(item.expedienteId); });
                var ver = contrato && contrato.versiones && contrato.versiones[0];

                var docNombre = contrato ? (contrato.titulo || contrato.codigo) : (item.tituloContexto || 'Documento jurídico');
                var clienteNombre = expediente ? (expediente.codigo + ' · ' + expediente.titulo) : (contrato ? contrato.codigo : 'General');
                var verTxt = ver ? (ver.numero + (ver.fecha ? ' · ' + ver.fecha : '')) : 'Propuesta inicial';
                var aprobado = item.estadoRevision === 'APROBADO_ABOGADA';
                var modTxt = item.modelo || DATA.modelo || 'OpenAI';

                var diffHtml = '';
                if (diffs.length) {
                    diffHtml = diffs.map(function (d) {
                        return '<div style="margin-bottom:14px;">' +
                            '<div style="font-size:12.5px;font-weight:700;color:var(--navy);margin-bottom:6px;">' + esc(d.aspecto || 'Modificación contractual') + '</div>' +
                            '<div class="th-diff-grid">' +
                                '<div class="th-diff-col">' +
                                    '<div class="th-diff-col-head">Texto actual</div>' +
                                    '<div class="th-diff-col-body">' + esc(d.antes || 'Sin texto previo registrado.') + '</div>' +
                                '</div>' +
                                '<div class="th-diff-col proposed">' +
                                    '<div class="th-diff-col-head">' + ICO.check + ' Texto propuesto</div>' +
                                    '<div class="th-diff-col-body">' +
                                        '<div class="th-diff-highlight">' + esc(d.ahora || '') + '</div>' +
                                        (d.impacto ? '<div style="margin-top:8px;font-size:12px;color:var(--text-sec);">Impacto: ' + esc(d.impacto) + '</div>' : '') +
                                    '</div>' +
                                '</div>' +
                            '</div></div>';
                    }).join('');
                } else {
                    var textoActual = 'El análisis no incluyó un fragmento de referencia para comparar.';
                    var textoPropuesto = borrador || r.resumenEjecutivo || 'Sin borrador textual.';
                    diffHtml = '<div class="th-diff-grid">' +
                        '<div class="th-diff-col">' +
                            '<div class="th-diff-col-head">Texto actual</div>' +
                            '<div class="th-diff-col-body">' + esc(textoActual) + '</div>' +
                        '</div>' +
                        '<div class="th-diff-col proposed">' +
                            '<div class="th-diff-col-head">' + ICO.check + ' Texto propuesto</div>' +
                            '<div class="th-diff-col-body">' +
                                '<div class="th-diff-highlight">' + esc(textoPropuesto) + '</div>' +
                            '</div>' +
                        '</div>' +
                    '</div>';
                }

                var revEl = document.getElementById('thReviewView');
                revEl.innerHTML =
                    '<div class="th-rev-header">' +
                        '<div class="th-rev-back-title">' +
                            '<button type="button" class="th-icon-btn" id="thRevBackTop" title="Volver">' + ICO.back + '</button>' +
                            '<h2>Propuesta de modificación contractual</h2>' +
                        '</div>' +
                        '<span class="th-model-pill" style="cursor:default !important;"><span class="th-model-label">Modelo de IA</span>' + esc(modTxt) + '</span>' +
                    '</div>' +

                    '<div class="th-rev-hero">' +
                        '<img src="' + AVATAR_URL + '" class="th-avatar-sm" style="width:68px;height:68px;" alt="Themis IA" />' +
                        '<div class="th-rev-hero-bubble">' +
                            '<h3>He preparado una propuesta de modificación</h3>' +
                            '<p>Para <strong>' + esc(docNombre) + '</strong>. Revisa la comparación y decide si deseas aprobarla.</p>' +
                        '</div>' +
                    '</div>' +

                    '<div class="th-rev-meta-bar">' +
                        '<div class="th-rev-meta-item"><span class="th-rev-meta-ico">' + ICO.doc + '</span><div><div class="th-rev-meta-lbl">Documento</div><div class="th-rev-meta-val">' + esc(docNombre) + '</div></div></div>' +
                        '<div class="th-rev-meta-item"><span class="th-rev-meta-ico">' + ICO.folder + '</span><div><div class="th-rev-meta-lbl">Referencia</div><div class="th-rev-meta-val">' + esc(clienteNombre) + '</div></div></div>' +
                        '<div class="th-rev-meta-item"><span class="th-rev-meta-ico">' + ICO.layers + '</span><div><div class="th-rev-meta-lbl">Versión actual</div><div class="th-rev-meta-val">' + esc(verTxt) + '</div></div></div>' +
                    '</div>' +

                    '<div class="th-rev-grid">' +
                        '<div class="th-rev-card">' +
                            '<div class="th-rev-card-head">' +
                                '<span class="th-proposal-ico" style="background:var(--gold-bg);color:var(--gold);">' + ICO.doc + '</span>' +
                                '<div><h4>Propuesta de cambio</h4><p>' + esc(item.prompt || 'Comparación de propuesta generada') + '</p></div>' +
                            '</div>' +
                            diffHtml +
                        '</div>' +

                        '<div class="th-rev-side">' +
                            '<div class="th-rev-card th-rev-card-gold">' +
                                '<div class="th-rev-card-head" style="margin-bottom:6px;">' +
                                    '<span class="th-proposal-ico" style="background:var(--gold-bg);color:var(--gold);">' + ICO.shield + '</span>' +
                                    '<div><h4>Revisión del análisis</h4><p>La aprobación registra la revisión del resultado. El texto del contrato se gestiona en Contratos.</p></div>' +
                                '</div>' +
                                '<ul class="th-trace-list">' +
                                    '<li><span style="color:var(--blue);">' + ICO.clock + '</span><span>Se registrará en la auditoría de análisis jurídicos.</span></li>' +
                                    '<li><span style="color:var(--blue);">' + ICO.layers + '</span><span>Se conservarán todas las versiones anteriores.</span></li>' +
                                    '<li><span style="color:var(--blue);">' + ICO.userCheck + '</span><span>Quedará trazabilidad del usuario que autoriza.</span></li>' +
                                '</ul>' +
                            '</div>' +

                            '<div class="th-rev-card">' +
                                '<div class="th-rev-card-head" style="margin-bottom:8px;">' +
                                    '<span class="th-proposal-ico">' + ICO.doc + '</span>' +
                                    '<div><h4>Auditoría</h4></div>' +
                                '</div>' +
                                '<div class="th-ctx-kv"><span class="th-ctx-k">Generado por</span><span class="th-ctx-v">Themis IA (' + esc(modTxt) + ')</span></div>' +
                                '<div class="th-ctx-kv"><span class="th-ctx-k">Fecha y hora</span><span class="th-ctx-v">' + esc(item.fechaCreacion || 'Ahora') + '</span></div>' +
                                '<div class="th-ctx-kv"><span class="th-ctx-k">Estado</span>' +
                                    (aprobado
                                        ? '<span class="th-pill th-pill-ok">Aprobado (' + esc(item.aprobadoPor || '') + ')</span>'
                                        : '<span class="th-pill th-pill-warn">Pendiente de autorización</span>') +
                                '</div>' +
                            '</div>' +
                        '</div>' +
                    '</div>' +

                    '<div class="th-rev-footer">' +
                        '<div style="display:flex;gap:8px;flex-wrap:wrap;">' +
                            '<button type="button" class="th-btn-sec" id="thRevBackFoot">' + ICO.back + ' Volver a la conversación</button>' +
                            (contrato ? '<a class="th-btn-sec" style="text-decoration:none;" href="' + URL_CONTRATOS + '">Ir a Contratos ' + ICO.extLink + '</a>' : '') +
                        '</div>' +
                        '<div class="th-rev-footer-acts">' +
                            '<button type="button" class="th-btn-danger" id="thRevReject">' + ICO.trash + ' Rechazar</button>' +
                            '<button type="button" class="th-btn-sec" id="thRevEdit">' + ICO.edit + ' Editar propuesta</button>' +
                            '<button type="button" class="th-btn-primary" id="thRevApprove"' + (aprobado ? ' disabled' : '') + '>' + ICO.check + (aprobado ? ' Aprobado' : ' Registrar aprobación') + '</button>' +
                        '</div>' +
                    '</div>';

                document.getElementById('thMain').classList.add('is-reviewing');

                function cerrarRevision() {
                    document.getElementById('thMain').classList.remove('is-reviewing');
                }
                document.getElementById('thRevBackTop').addEventListener('click', cerrarRevision);
                document.getElementById('thRevBackFoot').addEventListener('click', cerrarRevision);

                document.getElementById('thRevReject').addEventListener('click', function () {
                    Swal.fire({
                        title: 'Propuesta descartada',
                        text: 'No se aplicaron cambios. Puedes indicar un nuevo ajuste en la conversación.',
                        icon: 'info',
                        confirmButtonText: 'Volver al chat'
                    }).then(function () { cerrarRevision(); });
                });

                document.getElementById('thRevEdit').addEventListener('click', function () {
                    Swal.fire({
                        title: 'Editar propuesta',
                        input: 'textarea',
                        inputValue: borrador || r.resumenEjecutivo || '',
                        inputAttributes: { rows: 6 },
                        showCancelButton: true,
                        confirmButtonText: 'Enviar ajuste al compositor',
                        cancelButtonText: 'Cancelar'
                    }).then(function (ans) {
                        if (!ans.isConfirmed) return;
                        cerrarRevision();
                        ['thContrato', 'thExpediente'].forEach(function (id) {
                            var selector = document.getElementById(id);
                            selector.value = (id === 'thContrato' ? item.contratoId : item.expedienteId) || '0';
                            if (!selector.value) selector.value = '0';
                            selector.dispatchEvent(new Event('change', { bubbles: true }));
                        });
                        var p = document.getElementById('thPrompt');
                        p.value = 'Ajusta esta propuesta manteniendo el contexto:\n' + (ans.value || '').trim();
                        p.focus();
                    });
                });

                var btnApp = document.getElementById('thRevApprove');
                if (btnApp && !aprobado) {
                    btnApp.addEventListener('click', function () {
                        aprobarAnalisis(item, wrapNode, function () {
                            cerrarRevision();
                        });
                    });
                }
            }

            function aprobarAnalisis(item, wrapNode, onDone) {
                Swal.fire({
                    title: 'Aprobar propuesta revisada',
                    text: 'Se registrará en auditoría que la abogada revisó y autorizó este resultado.',
                    input: 'text',
                    inputPlaceholder: 'Observación opcional...',
                    icon: 'question',
                    showCancelButton: true,
                    confirmButtonText: 'Sí, aprobar',
                    cancelButtonText: 'Cancelar'
                }).then(function (ans) {
                    if (!ans.isConfirmed) return;
                    var fd = new FormData();
                    fd.append('op', 'aprobar');
                    fd.append('analisisId', item.analisisId);
                    fd.append('observacion', ans.value || '');
                    enviarCambio(fd)
                        .then(function (res) {
                            if (!res.success) { Swal.fire('Atención', res.error || 'No se pudo aprobar', 'warning'); return; }
                            item.estadoRevision = 'APROBADO_ABOGADA';
                            item.aprobadoPor = res.aprobadoPor;
                            item.fechaAprobacion = res.fecha;
                            if (wrapNode && wrapNode.parentNode) {
                                var nuevoNodo = renderRespuestaNodo(item);
                                wrapNode.parentNode.replaceChild(nuevoNodo, wrapNode);
                            }
                            renderHistorial();
                            Swal.fire('Aprobado', 'Constancia registrada en auditoría.', 'success').then(function () {
                                if (onDone) onDone();
                            });
                        });
                });
            }

            function renderRespuestaNodo(item) {
                var r = item.resultado || {};
                if (typeof r === 'string') { try { r = JSON.parse(r); } catch (e) { r = { resumenEjecutivo: r }; } }

                var requiereRevision = r.requiereRevision === true;
                var mostrarRevision = r.esRevisionDocumental === true || item.estadoRevision === 'APROBADO_ABOGADA';
                var riesgos = mostrarRevision && r.riesgos || [];
                var clausulas = mostrarRevision && r.clausulasAusentesOInconsistentes || [];
                var diffs = mostrarRevision && r.diferenciasVersiones || [];
                var fechas = r.fechasYObligaciones || [];
                var fuentes = r.fuentesCitadas || [];
                var referenciasWeb = (r.referenciasWeb || []).filter(function (referencia) {
                    return referencia && /^https?:\/\//i.test(referencia.url || '');
                });
                var enlacesWeb = referenciasWeb.length ? '<div class="th-web-refs"><div class="th-web-refs-title">Fuentes oficiales verificadas</div><ul>' +
                    referenciasWeb.map(function (referencia) {
                        return '<li><a href="' + esc(referencia.url) + '" target="_blank" rel="noopener noreferrer">' +
                            esc(referencia.titulo || referencia.url) + '</a></li>';
                    }).join('') + '</ul></div>' : '';
                var advs = (r.advertencias || []).filter(function (a) {
                    return !/(no se genera.*pdf|procesador de texto|borrador de apoyo|validaci[oó]n de abogada|plantilla b[aá]sica|debe ser revisado.*abogado)/i.test(String(a || ''));
                });
                var borrador = (r.borradorSugerido || '').trim();
                var accion = (r.accionValidada === true && r.accionPropuesta && r.accionPropuesta.tipo) ? r.accionPropuesta : null;
                var promptLower = (item.prompt || '').toLowerCase();
                var textoAccion = accion ? ((accion.tipo || '') + ' ' + (accion.resumen || '')) : '';
                var esOperacionExterna = /\b(notion|calendario|reunion|reunión|agenda|agendar|tarea)\b/i.test(promptLower + ' ' + textoAccion)
                    && !riesgos.length && !clausulas.length && !diffs.length && !borrador;
                var tieneContenidoDocumental = riesgos.length || clausulas.length || diffs.length || fechas.length || borrador;
                var esPropuestaContractual = mostrarRevision && Boolean((borrador || diffs.length) && !esOperacionExterna);
                var pideExportar = /\b(pdf|word|doc|docx|exporta|exportar|descarga|descargar|imprim|informe|reporte|contrato|borrador|clausul|cláusul|riesgo)\b/i.test(promptLower);

                var wrap = document.createElement('div');
                wrap.className = 'th-msg-ai';

                function buildAccionHtml(ac) {
                    if (!ac) return '';
                    var estEj = r.estadoEjecucion || 'PENDIENTE';
                    var yaEjec = estEj === 'EJECUTADA';
                    var yaRech = estEj === 'RECHAZADA';
                    var badge = yaEjec ? '<span class="th-pill th-pill-ok">Aplicada</span>'
                        : (yaRech ? '<span class="th-pill th-pill-red">Rechazada</span>'
                        : '<span class="th-pill th-pill-warn">Pendiente de aprobación</span>');
                    var reg = ac.registroAfectado || ac.codigo || ac.tipo;
                    var act = ac.estadoActual || (String(ac.tipo || '').indexOf('CREAR_') === 0 ? 'Nuevo registro' : 'Registro existente');
                    var cam = ac.cambioPropuesto || ac.resumen || '';
                    var dst = ac.destino || (ac.tipo === 'SINCRONIZAR_NOTION' ? 'Notion + Auditoría' : 'Módulo Legal');
                    return '<div class="th-proposal-card th-action-card">' +
                        '<div class="th-action-card-head">' +
                            '<strong>Propuesta de operación (' + esc(ac.tipo) + ')</strong>' + badge +
                        '</div>' +
                        '<div class="th-action-grid">' +
                            '<div><span>Registro afectado</span><strong>' + esc(reg) + '</strong></div>' +
                            '<div><span>Destino</span><strong>' + esc(dst) + '</strong></div>' +
                            '<div><span>Información actual</span><strong>' + esc(act) + '</strong></div>' +
                            '<div><span>Cambio propuesto</span><strong>' + esc(cam) + '</strong></div>' +
                        '</div>' +
                        '<div class="th-proposal-actions" style="margin-top:10px;">' +
                            '<button type="button" class="th-btn-primary th-btn-aplicar"' + ((yaEjec || yaRech) ? ' disabled' : '') + '>' + ICO.check + (yaEjec ? ' Aplicada' : ' Aprobar y aplicar') + '</button>' +
                            '<button type="button" class="th-btn-danger th-btn-rechazar-acc"' + ((yaEjec || yaRech) ? ' disabled' : '') + '>' + ICO.trash + (yaRech ? ' Rechazada' : ' Rechazar') + '</button>' +
                        '</div>' +
                    '</div>';
                }

                function bindAccion(container, ac) {
                    if (!ac) return;
                    var btnAcc = container.querySelector('.th-btn-aplicar');
                    var btnRech = container.querySelector('.th-btn-rechazar-acc');
                    if (btnAcc) {
                        btnAcc.addEventListener('click', function () {
                            var fd = new FormData();
                            fd.append('op', 'aplicar_accion');
                            fd.append('analisisId', item.analisisId);
                            btnAcc.disabled = true;
                            if (btnRech) btnRech.disabled = true;
                            var campos = ac.campos || {};
                            var detalle = [ac.registroAfectado || ac.codigo || ac.tipo, ac.cambioPropuesto || ac.resumen, campos.fecha]
                                .filter(Boolean).join(' · ');
                            confirmarCambio(fd, '¿Aprobar y aplicar operación?', detalle)
                                .then(function (res) {
                                    if (res.success) {
                                        r.estadoEjecucion = 'EJECUTADA';
                                        btnAcc.textContent = 'Aplicada';
                                        Swal.fire('Actualizado', res.mensaje || 'Cambio aplicado correctamente.', 'success');
                                    } else {
                                        btnAcc.disabled = false;
                                        if (btnRech) btnRech.disabled = false;
                                        if (!res.cancelada) Swal.fire('No permitido', res.error || 'No se pudo aplicar el cambio.', 'warning');
                                    }
                                });
                        });
                    }
                    if (btnRech) {
                        btnRech.addEventListener('click', function () {
                            var fd = new FormData();
                            fd.append('op', 'rechazar_accion');
                            fd.append('analisisId', item.analisisId);
                            btnRech.disabled = true;
                            if (btnAcc) btnAcc.disabled = true;
                            confirmarCambio(fd, '¿Rechazar esta propuesta?', 'La operación no se ejecutará y quedará constancia en auditoría.')
                                .then(function (res) {
                                    if (res.success) {
                                        r.estadoEjecucion = 'RECHAZADA';
                                        btnRech.textContent = 'Rechazada';
                                        Swal.fire('Rechazada', res.mensaje || 'Propuesta rechazada.', 'info');
                                    } else {
                                        btnRech.disabled = false;
                                        if (btnAcc) btnAcc.disabled = false;
                                        if (!res.cancelada) Swal.fire('Atención', res.error || 'No se pudo rechazar.', 'warning');
                                    }
                                });
                        });
                    }
                }

                var horaMsg = (item.fechaCreacion || '').split(' ').pop() || item.fechaCreacion || '';

                // Caso 1: Conversación natural / consulta de registros / investigación
                if (!mostrarRevision && !tieneContenidoDocumental && !fuentes.length) {
                    var txtResp = r.resumenEjecutivo || 'Listo. ¿En qué más te ayudo?';
                    var mdHtml = renderMarkdown(txtResp);
                    var tieneTabla = mdHtml.indexOf('th-md-tbl') !== -1;

                    // Acciones contextuales únicamente cuando hay tabla de registros o códigos autorizados
                    var ctxActionsHtml = '';
                    if (tieneTabla) {
                        var codExpMatches = (txtResp.match(/\bEXP-[A-Z0-9-]+\b/gi) || []).filter(function (v, i, a) { return a.indexOf(v.toUpperCase()) === i; });
                        var codCtrMatches = (txtResp.match(/\bCTR-[A-Z0-9-]+\b/gi) || []).filter(function (v, i, a) { return a.indexOf(v.toUpperCase()) === i; });
                        var linksReg = '';
                        codExpMatches.slice(0, 3).forEach(function (cod) {
                            var eo = (DATA.expedientes || []).find(function (e) { return (e.codigo || '').toUpperCase() === cod.toUpperCase(); });
                            if (eo) linksReg += '<a class="th-btn-sm" href="' + URL_FICHA + '?id=' + eo.id + '">Ficha ' + esc(cod.toUpperCase()) + ' ' + ICO.extLink + '</a>';
                        });
                        if (codCtrMatches.length) {
                            linksReg += '<a class="th-btn-sm" href="' + URL_CONTRATOS + '">Ir a Contratos ' + ICO.extLink + '</a>';
                        }
                        ctxActionsHtml = '<div class="th-shortcuts">' +
                            linksReg +
                            '<button type="button" class="th-btn-sm th-btn-export-tbl">' + ICO.download + ' Exportar listado</button>' +
                            '<button type="button" class="th-btn-sm th-btn-follow-tbl">' + ICO.edit + ' Proponer seguimiento</button>' +
                        '</div>';
                    }

                    wrap.innerHTML =
                        '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis IA" />' +
                        '<div class="th-ai-body">' +
                            '<div class="th-ai-head"><h3 class="th-ai-title">Themis IA</h3><time class="th-ai-sub">' + esc(horaMsg) + '</time></div>' +
                            '<div class="th-prose">' + mdHtml + '</div>' + enlacesWeb +
                            ctxActionsHtml +
                            buildAccionHtml(accion) +
                        '</div>';
                    bindAccion(wrap, accion);

                    var btnExpTbl = wrap.querySelector('.th-btn-export-tbl');
                    if (btnExpTbl) {
                        btnExpTbl.addEventListener('click', function () {
                            var tbl = wrap.querySelector('table.th-md-tbl');
                            if (!tbl) return;
                            var csvRows = [];
                            tbl.querySelectorAll('tr').forEach(function (trEl) {
                                var cols = [];
                                trEl.querySelectorAll('th,td').forEach(function (cell) {
                                    cols.push('"' + (cell.textContent || '').replace(/"/g, '""').trim() + '"');
                                });
                                if (cols.length) csvRows.push(cols.join(';'));
                            });
                            var blob = new Blob(['\ufeff' + csvRows.join('\r\n')], { type: 'text/csv;charset=utf-8;' });
                            var url = URL.createObjectURL(blob);
                            var a = document.createElement('a');
                            a.href = url;
                            a.download = 'Themis_Listado.csv';
                            document.body.appendChild(a);
                            a.click();
                            document.body.removeChild(a);
                            setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
                        });
                    }
                    var btnFolTbl = wrap.querySelector('.th-btn-follow-tbl');
                    if (btnFolTbl) {
                        btnFolTbl.addEventListener('click', function () {
                            var p = document.getElementById('thPrompt');
                            p.value = 'Propón una tarea o evento de seguimiento para el registro prioritario de este listado.';
                            p.focus();
                        });
                    }
                    return wrap;
                }

                // Caso 2: Propuesta de modificación contractual o análisis estructurado
                var cAlto = 0, cMedio = 0, cBajo = 0;
                riesgos.forEach(function (x) {
                    var nv = (x.nivel || '').toUpperCase();
                    if (nv === 'ALTO') cAlto++;
                    else if (nv === 'MEDIO') cMedio++;
                    else cBajo++;
                });

                var bodyHtml =
                    '<div class="th-ai-head"><h3 class="th-ai-title">Themis IA</h3><time class="th-ai-sub">' + esc(horaMsg) + '</time></div>' +
                    (r.resumenEjecutivo ? '<div class="th-prose">' + renderMarkdown(r.resumenEjecutivo) + '</div>' : '') + enlacesWeb;

                // Tarjeta contextual compacta tipo Ref 2 cuando hay propuesta/borrador/comparación
                if (esPropuestaContractual) {
                    var aprobado = item.estadoRevision === 'APROBADO_ABOGADA';
                    var subProp = item.tituloContexto && item.tituloContexto !== 'Consulta Themis IA'
                        ? item.tituloContexto
                        : (borrador ? 'Borrador / Cláusula sugerida' : 'Comparación de versiones');
                    bodyHtml +=
                        '<div class="th-proposal-card">' +
                            '<div class="th-proposal-row">' +
                                '<div class="th-proposal-left">' +
                                    '<span class="th-proposal-ico">' + ICO.doc + '</span>' +
                                    '<div style="min-width:0;">' +
                                        '<div class="th-proposal-title">Propuesta de modificación</div>' +
                                        '<div class="th-proposal-sub">' + esc(subProp) + '</div>' +
                                    '</div>' +
                                '</div>' +
                                '<div class="th-proposal-right">' +
                                    (aprobado
                                        ? '<span class="th-pill th-pill-ok">Aprobada (' + esc(item.aprobadoPor || '') + ')</span>'
                                        : '<span class="th-pill th-pill-ok">Lista para revisar</span>') +
                                    '<button type="button" class="th-icon-btn th-btn-toggle-prev" style="width:28px;height:28px;border:none !important;" title="Ver vista previa">' + ICO.chevDown + '</button>' +
                                '</div>' +
                            '</div>' +
                            '<div class="th-proposal-preview" style="display:none;">' + esc(borrador || (diffs[0] ? diffs[0].ahora : '')) + '</div>' +
                            '<div class="th-proposal-actions">' +
                                '<button type="button" class="th-btn-primary th-btn-open-review">' + ICO.eye + ' Revisar propuesta</button>' +
                                (diffs.length ? '<button type="button" class="th-btn-sec th-btn-open-compare">' + ICO.compare + ' Comparar cambios</button>' : '') +
                                (requiereRevision && !aprobado ? '<button type="button" class="th-btn-sec th-btn-review">' + ICO.userCheck + ' Registrar aprobación</button>' : '') +
                            '</div>' +
                            (!aprobado
                                ? '<div class="th-amber-note">' + ICO.info + '<span>La aprobación quedará registrada en el historial del análisis.</span></div>'
                                : '') +
                        '</div>';
                }

                // Secciones tabuladas si hay riesgos, cláusulas o fechas
                if (mostrarRevision || fechas.length || fuentes.length) {
                    var tid = ++TAB_SEQ;
                    var verdictCls = cAlto > 0 ? 'high' : (cMedio > 0 ? 'med' : '');
                    var verdictTxt = cAlto > 0
                        ? (cAlto + (cAlto === 1 ? ' riesgo alto requiere atención' : ' riesgos altos requieren atención'))
                        : (cMedio > 0 ? (cMedio + ' observación(es) de nivel medio por revisar') : 'Sin riesgos altos detectados');
                    if (clausulas.length > 0) verdictTxt += ' · ' + clausulas.length + ' cláusula(s) por revisar';

                    bodyHtml +=
                        '<div class="th-tabs" role="tablist" aria-label="Secciones del análisis">' +
                            '<button type="button" class="th-tab" role="tab" id="tab-res-' + tid + '" aria-controls="panel-res-' + tid + '" aria-selected="true" tabindex="0">Resumen</button>' +
                            (mostrarRevision ? '<button type="button" class="th-tab" role="tab" id="tab-rie-' + tid + '" aria-controls="panel-rie-' + tid + '" aria-selected="false" tabindex="-1">Riesgos (' + riesgos.length + ')</button>' +
                            '<button type="button" class="th-tab" role="tab" id="tab-cla-' + tid + '" aria-controls="panel-cla-' + tid + '" aria-selected="false" tabindex="-1">Cláusulas (' + clausulas.length + ')</button>' : '') +
                            '<button type="button" class="th-tab" role="tab" id="tab-fue-' + tid + '" aria-controls="panel-fue-' + tid + '" aria-selected="false" tabindex="-1">Fechas y fuentes (' + (fechas.length + fuentes.length) + ')</button>' +
                        '</div>';

                    bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-res-' + tid + '" aria-labelledby="tab-res-' + tid + '">' +
                        (mostrarRevision ? '<div class="th-verdict ' + verdictCls + '">' +
                            '<span class="th-verdict-txt">' + esc(verdictTxt) + '</span>' +
                            '<div class="th-verdict-counts">' +
                                '<span class="th-pill th-pill-red">' + cAlto + ' Alto</span>' +
                                '<span class="th-pill th-pill-warn">' + cMedio + ' Medio</span>' +
                                '<span class="th-pill th-pill-ok">' + cBajo + ' Bajo</span>' +
                            '</div>' +
                        '</div>' : '') +
                        (fuentes.length ? '<span class="th-cite-chip">' + esc(fuentes[0]) + '</span>' : '') +
                    '</div>';

                    if (mostrarRevision) {
                    bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-rie-' + tid + '" aria-labelledby="tab-rie-' + tid + '" hidden>';
                    if (!riesgos.length) bodyHtml += '<div class="th-prose" style="color:var(--text-sec);">No se detectaron riesgos en este análisis.</div>';
                    else bodyHtml += riesgos.map(function (x, idx) {
                        var nv = (x.nivel || 'BAJO').toUpperCase();
                        var cls = nv === 'ALTO' ? 'th-pill-red' : (nv === 'MEDIO' ? 'th-pill-warn' : 'th-pill-ok');
                        var lbl = nv === 'ALTO' ? 'Alto' : (nv === 'MEDIO' ? 'Medio' : 'Bajo');
                        return '<details class="th-det"' + (idx === 0 ? ' open' : '') + '>' +
                            '<summary><span>' + esc(x.titulo) + '</span><span class="th-pill ' + cls + '">' + lbl + '</span></summary>' +
                            '<div class="th-det-body"><div>' + esc(x.detalle) + '</div><span class="th-cite-chip">Fuente: ' + esc(x.cita || 'No verificable con la fuente provista') + '</span></div>' +
                        '</details>';
                    }).join('');
                    bodyHtml += '</div>';

                    bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-cla-' + tid + '" aria-labelledby="tab-cla-' + tid + '" hidden>';
                    if (!clausulas.length) bodyHtml += '<div class="th-prose" style="color:var(--text-sec);">No se reportaron cláusulas ausentes o inconsistentes.</div>';
                    else bodyHtml += clausulas.map(function (x, idx) {
                        return '<details class="th-det"' + (idx === 0 ? ' open' : '') + '>' +
                            '<summary><span>' + esc(x.clausula) + '</span><span class="th-pill th-pill-warn">Por revisar</span></summary>' +
                            '<div class="th-det-body"><div>' + esc(x.detalle) + '</div><span class="th-cite-chip">Fuente: ' + esc(x.cita || 'No verificable con la fuente provista') + '</span></div>' +
                        '</details>';
                    }).join('');
                    bodyHtml += '</div>';

                    }
                    bodyHtml += '<div class="th-tabpanel" role="tabpanel" id="panel-fue-' + tid + '" aria-labelledby="tab-fue-' + tid + '" hidden>';
                    if (fechas.length) {
                        if (r.permiteObligaciones === true && fechas.length > 1) {
                            bodyHtml += '<div style="margin-bottom:8px;display:flex;justify-content:flex-end;">' +
                                '<button type="button" class="th-btn-sm th-btn-cal-lote">📅 Agendar todas en Calendario (' + fechas.length + ')</button>' +
                                '</div>';
                        }
                        bodyHtml += fechas.map(function (x, i) {
                            return '<div class="th-item" style="display:flex;justify-content:space-between;gap:10px;align-items:center;flex-wrap:wrap;">' +
                                '<div style="flex:1;min-width:200px;"><span class="th-pill th-pill-blue">' + esc(x.fecha || 'Sin fecha') + '</span> <strong>' + esc(x.obligacion) + '</strong>' +
                                (x.choque ? ' <span class="th-pill th-pill-warn">' + esc(x.choque) + '</span>' : '') +
                                '<div style="font-size:12px;color:var(--text-sec);margin-top:3px;">Responsable: ' + esc(x.responsable || 'Por asignar') + '</div>' +
                                '<span class="th-cite-chip">' + esc(x.cita || '-') + '</span></div>' +
                                (r.permiteObligaciones === true && x.cita ? '<div style="display:flex;gap:6px;">' +
                                    '<button type="button" class="th-btn-sm th-btn-tarea" data-tidx="' + i + '">+ Tarea</button>' +
                                    '<button type="button" class="th-btn-sm th-btn-cal" data-cidx="' + i + '">+ Calendario</button>' +
                                '</div>' : '') + '</div>';
                        }).join('');
                    }
                    if (fuentes.length) bodyHtml += '<div class="th-item">' + fuentes.map(function (f) { return '• ' + esc(f); }).join('<br/>') + '</div>';
                    if (advs.length) bodyHtml += '<div class="th-item" style="background:var(--gold-bg);color:var(--gold-fg);">' + advs.map(function (a) { return esc(a); }).join('<br/>') + '</div>';
                    bodyHtml += '</div>';
                }

                // Atajos de exportación y navegación reales
                var shortcutsHtml = '';
                if (!esOperacionExterna && tieneContenidoDocumental) shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-copy-res">Copiar resumen</button>';
                if (borrador) shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-copy">Copiar borrador</button>';
                if (!esOperacionExterna && tieneContenidoDocumental) {
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-bitacora" title="Enviar respuesta a la bitácora del expediente">📋 Bitácora</button>';
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-criterio" title="Guardar como Consulta / Criterio Jurídico en Biblioteca">📚 Criterio</button>';
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-resp-tarea" title="Crear tarea vinculada en Tareas">+ Tarea</button>';
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-resp-cal" title="Agendar vencimiento o recordatorio en Calendario">📅 Calendario</button>';
                }
                if (!esOperacionExterna && (borrador || riesgos.length || clausulas.length || diffs.length || pideExportar)) {
                    shortcutsHtml += '<button type="button" class="th-btn-sm th-btn-word">' + ICO.download + ' Word</button>' +
                        '<button type="button" class="th-btn-sm th-btn-pdf">' + ICO.printer + ' PDF</button>';
                }
                if (shortcutsHtml) bodyHtml += '<div class="th-shortcuts">' + shortcutsHtml + '</div>';
                if (requiereRevision && !esPropuestaContractual && item.estadoRevision !== 'APROBADO_ABOGADA')
                    bodyHtml += '<button type="button" class="th-btn-sec th-btn-review">Registrar aprobación</button>';
                bodyHtml += buildAccionHtml(accion);

                wrap.innerHTML = '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis IA" /><div class="th-ai-body">' + bodyHtml + '</div>';
                bindAccion(wrap, accion);

                // Eventos de tarjeta de propuesta
                var btnPrev = wrap.querySelector('.th-btn-toggle-prev');
                var boxPrev = wrap.querySelector('.th-proposal-preview');
                if (btnPrev && boxPrev) {
                    btnPrev.addEventListener('click', function () {
                        boxPrev.style.display = (boxPrev.style.display === 'none') ? 'block' : 'none';
                    });
                }
                var btnRevOpen = wrap.querySelector('.th-btn-open-review');
                if (btnRevOpen) btnRevOpen.addEventListener('click', function () { abrirVistaRevision(item, wrap); });
                var btnCmpOpen = wrap.querySelector('.th-btn-open-compare');
                if (btnCmpOpen) btnCmpOpen.addEventListener('click', function () { abrirVistaRevision(item, wrap); });

                var btnAp = wrap.querySelector('.th-btn-review');
                if (btnAp) btnAp.addEventListener('click', function () { aprobarAnalisis(item, wrap); });

                // Tabs accesibles
                var tabs = wrap.querySelectorAll('[role="tab"]');
                var panels = wrap.querySelectorAll('[role="tabpanel"]');
                function activarTab(tabEl) {
                    tabs.forEach(function (t) { t.setAttribute('aria-selected', 'false'); t.setAttribute('tabindex', '-1'); });
                    panels.forEach(function (p) { p.hidden = true; });
                    tabEl.setAttribute('aria-selected', 'true');
                    tabEl.setAttribute('tabindex', '0');
                    var target = wrap.querySelector('#' + tabEl.getAttribute('aria-controls'));
                    if (target) target.hidden = false;
                }
                tabs.forEach(function (t, idx) {
                    t.addEventListener('click', function () { activarTab(t); });
                    t.addEventListener('keydown', function (ev) {
                        if (ev.key === 'ArrowRight') { var n = tabs[(idx + 1) % tabs.length]; n.focus(); activarTab(n); }
                        else if (ev.key === 'ArrowLeft') { var p = tabs[(idx - 1 + tabs.length) % tabs.length]; p.focus(); activarTab(p); }
                    });
                });

                wrap.querySelectorAll('.th-btn-tarea').forEach(function (btnT) {
                    btnT.addEventListener('click', function () {
                        var ob = fechas[parseInt(btnT.getAttribute('data-tidx'), 10)];
                        if (!ob) return;
                        var fd = new FormData();
                        fd.append('op', 'crear_tarea');
                        fd.append('analisisId', item.analisisId);
                        fd.append('indice', btnT.getAttribute('data-tidx'));
                        confirmarCambio(fd, '¿Crear esta tarea?', [ob.obligacion, ob.responsable, ob.fecha].filter(Boolean).join(' · '))
                            .then(function (res) {
                                if (res.success) { btnT.textContent = 'Tarea #' + res.tareaId; btnT.disabled = true; }
                                else if (!res.cancelada) Swal.fire('Atención', res.error || 'No se pudo crear la tarea.', 'warning');
                            });
                    });
                });

                wrap.querySelectorAll('.th-btn-cal').forEach(function (btnC) {
                    btnC.addEventListener('click', function () {
                        var ob = fechas[parseInt(btnC.getAttribute('data-cidx'), 10)];
                        if (!ob) return;
                        var fd = new FormData();
                        fd.append('op', 'crear_evento');
                        fd.append('analisisId', item.analisisId);
                        fd.append('indice', btnC.getAttribute('data-cidx'));
                        confirmarCambio(fd, '¿Agendar este evento?', ob.obligacion + ' · ' + (ob.fecha || 'Sin fecha'))
                            .then(function (res) {
                                if (res.success) { btnC.textContent = 'Agendado'; btnC.disabled = true; }
                                else if (!res.cancelada) Swal.fire('Atención', res.error || 'No se pudo agendar.', 'warning');
                            });
                    });
                });

                var btnCalLote = wrap.querySelector('.th-btn-cal-lote');
                if (btnCalLote) {
                    btnCalLote.addEventListener('click', function () {
                        var fdL = new FormData();
                        fdL.append('op', 'crear_eventos_lote');
                        fdL.append('analisisId', item.analisisId);
                        var choques = fechas.filter(function (f) { return Boolean(f.choque); }).length;
                        var msgL = 'Se agendarán las fechas vigentes detectadas (' + fechas.length + ').' +
                            (choques ? (' Atención: ' + choques + ' fecha(s) tienen eventos existentes en el mismo día.') : '');
                        confirmarCambio(fdL, '¿Agendar todas las fechas en Calendario?', msgL)
                            .then(function (res) {
                                if (res.success) {
                                    btnCalLote.textContent = 'Agendadas (' + (res.creados || 0) + ')';
                                    btnCalLote.disabled = true;
                                    Swal.fire('Listo', 'Eventos agendados: ' + (res.creados || 0) + (res.omitidos ? (' · Omitidos (sin fecha/vencidos): ' + res.omitidos) : ''), 'success');
                                } else if (!res.cancelada) {
                                    Swal.fire('Atención', res.error || 'No se pudieron agendar.', 'warning');
                                }
                            });
                    });
                }

                var btnCopyRes = wrap.querySelector('.th-btn-copy-res');
                if (btnCopyRes && navigator.clipboard) {
                    btnCopyRes.addEventListener('click', function () {
                        navigator.clipboard.writeText(r.resumenEjecutivo || '').then(function () {
                            btnCopyRes.textContent = 'Copiado';
                            setTimeout(function () { btnCopyRes.textContent = 'Copiar resumen'; }, 1600);
                        });
                    });
                }
                var btnCopy = wrap.querySelector('.th-btn-copy');
                if (btnCopy && navigator.clipboard) {
                    btnCopy.addEventListener('click', function () {
                        navigator.clipboard.writeText(borrador).then(function () {
                            btnCopy.textContent = 'Copiado';
                            setTimeout(function () { btnCopy.textContent = 'Copiar borrador'; }, 1600);
                        });
                    });
                }

                function construirDocHtml() {
                    var estLbl = item.estadoRevision === 'APROBADO_ABOGADA'
                        ? ('Aprobado por ' + esc(item.aprobadoPor) + ' (' + esc(item.fechaAprobacion) + ')')
                        : 'Borrador de apoyo · Pendiente de validación por abogada';
                    var d = '<!DOCTYPE html><html><head><meta charset="utf-8"><title>' + esc(item.tituloContexto || 'Documento Legal') + '</title>' +
                        '<style>body{font-family:Calibri,Arial,sans-serif;color:#0F172A;margin:32px;line-height:1.5;}h1{color:#0B2545;font-size:20px;margin-bottom:4px;}h2{color:#1D63B8;font-size:14px;border-bottom:1px solid #E2E8F0;padding-bottom:4px;margin-top:18px;}.meta{font-size:12px;color:#64748B;margin-bottom:16px;}.box{background:#F8FAFC;border:1px solid #E2E8F0;padding:10px 12px;margin:8px 0;border-radius:6px;}</style></head><body>' +
                        '<div style="border-bottom:2px solid #0B2545;padding-bottom:10px;margin-bottom:14px;display:flex;align-items:center;gap:12px;"><img src="' + window.location.origin + '<%= ResolveUrl("~/Legal/img/numeros-one-logo.jpg") %>" alt="Números - Asesoría Legal y Tributaria" style="height:38px;width:auto;object-fit:contain;" /><div><strong style="color:#0B2545;">Números - Asesoría Legal y Tributaria</strong><div style="font-size:11px;color:#64748B;">Asistente Themis IA</div></div></div>' +
                        '<h1>' + esc(item.tituloContexto || 'Análisis Jurídico - Themis IA') + '</h1>' +
                        '<div class="meta">Fecha: ' + esc(item.fechaCreacion || 'Ahora') + ' · Estado: <strong>' + estLbl + '</strong></div>';
                    if (r.resumenEjecutivo) d += '<h2>Resumen / Análisis</h2><p>' + esc(r.resumenEjecutivo).replace(/\n/g, '<br/>') + '</p>';
                    if (riesgos.length) { d += '<h2>Riesgos detectados</h2>'; riesgos.forEach(function (x) { d += '<div class="box"><strong>[' + esc(x.nivel) + '] ' + esc(x.titulo) + '</strong><br/>' + esc(x.detalle) + '<br/><em>Fuente: ' + esc(x.cita) + '</em></div>'; }); }
                    if (clausulas.length) { d += '<h2>Cláusulas faltantes o inconsistentes</h2>'; clausulas.forEach(function (x) { d += '<div class="box"><strong>' + esc(x.clausula) + '</strong><br/>' + esc(x.detalle) + '<br/><em>Fuente: ' + esc(x.cita) + '</em></div>'; }); }
                    if (fechas.length) { d += '<h2>Fechas y obligaciones</h2>'; fechas.forEach(function (x) { d += '<div class="box"><strong>' + esc(x.fecha) + '</strong> — ' + esc(x.obligacion) + ' (Resp: ' + esc(x.responsable) + ')</div>'; }); }
                    if (borrador) d += '<h2>Borrador sugerido</h2><div class="box" style="white-space:pre-wrap;">' + esc(borrador) + '</div>';
                    if (fuentes.length) d += '<h2>Fuentes citadas</h2><ul>' + fuentes.map(function (f) { return '<li>' + esc(f) + '</li>'; }).join('') + '</ul>';
                    d += '</body></html>';
                    return d;
                }

                var btnWord = wrap.querySelector('.th-btn-word');
                if (btnWord) {
                    btnWord.addEventListener('click', function () {
                        var blob = new Blob(['\ufeff', construirDocHtml()], { type: 'application/msword' });
                        var url = URL.createObjectURL(blob);
                        var a = document.createElement('a');
                        a.href = url;
                        a.download = ((item.tituloContexto || 'Themis_Legal').replace(/[^a-z0-9_-]/gi, '_').substring(0, 40)) + '.doc';
                        document.body.appendChild(a);
                        a.click();
                        document.body.removeChild(a);
                        setTimeout(function () { URL.revokeObjectURL(url); }, 1000);
                    });
                }

                var btnPdf = wrap.querySelector('.th-btn-pdf');
                if (btnPdf) {
                    btnPdf.addEventListener('click', function () {
                        var w = window.open('', '_blank', 'width=860,height=720');
                        if (!w) return;
                        w.document.open();
                        w.document.write(construirDocHtml());
                        w.document.close();
                        setTimeout(function () { w.focus(); w.print(); }, 250);
                    });
                }

                // 1-clic: Guardar respuesta en Bitácora del expediente
                var btnBit = wrap.querySelector('.th-btn-bitacora');
                if (btnBit) {
                    btnBit.addEventListener('click', function () {
                        var exps = DATA.expedientes || [];
                        if (!exps.length) { Swal.fire('Sin expedientes', 'Crea primero un expediente en Asuntos para guardar en bitácora.', 'info'); return; }
                        var defExp = Number(item.expedienteId) || Number(exps[0].id);
                        var optsExp = exps.map(function (e) {
                            return '<option value="' + e.id + '"' + (Number(e.id) === defExp ? ' selected' : '') + '>' + esc((e.codigo ? e.codigo + ' · ' : '') + e.titulo) + '</option>';
                        }).join('');
                        var txtDef = (r.resumenEjecutivo || borrador || '').trim();
                        Swal.fire({
                            title: 'Guardar en Bitácora del Expediente',
                            html:
                                '<div style="text-align:left;display:grid;gap:8px;font-size:13px;">' +
                                    '<label style="font-weight:700;">Expediente</label>' +
                                    '<select id="swBitExp" class="swal2-input" style="margin:0;width:100%;font-size:13px;">' + optsExp + '</select>' +
                                    '<label style="font-weight:700;">Tipo de actuación</label>' +
                                    '<input id="swBitTipo" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="Análisis Themis IA" />' +
                                    '<label style="font-weight:700;">Detalle</label>' +
                                    '<textarea id="swBitDesc" class="swal2-textarea" style="margin:0;width:100%;height:110px;font-size:12.5px;">' + esc(txtDef) + '</textarea>' +
                                    '<label style="display:flex;align-items:center;gap:6px;font-size:12px;"><input type="checkbox" id="swBitInt" checked /> Nota interna (no visible en resumen al cliente)</label>' +
                                '</div>',
                            showCancelButton: true,
                            confirmButtonText: 'Guardar en Bitácora',
                            cancelButtonText: 'Cancelar',
                            preConfirm: function () {
                                var desc = (document.getElementById('swBitDesc').value || '').trim();
                                if (!desc) { Swal.showValidationMessage('Escribe el detalle de la bitácora.'); return false; }
                                return {
                                    expedienteId: parseInt(document.getElementById('swBitExp').value, 10),
                                    tipoActuacion: (document.getElementById('swBitTipo').value || 'Análisis Themis IA').trim(),
                                    descripcion: desc,
                                    esNotaInterna: document.getElementById('swBitInt').checked
                                };
                            }
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !ans.value) return;
                            fetch('GuardarBitacora.ashx', {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                                body: JSON.stringify(ans.value)
                            }).then(function (resp) { return resp.json(); }).then(function (d) {
                                if (d && d.success) {
                                    btnBit.textContent = '✓ En Bitácora';
                                    btnBit.disabled = true;
                                    Swal.fire({ icon: 'success', title: 'Guardado en Bitácora', timer: 1400, showConfirmButton: false });
                                } else {
                                    Swal.fire('Error', (d && (d.error || d.mensaje)) || 'No se pudo guardar en bitácora.', 'error');
                                }
                            });
                        });
                    });
                }

                // 1-clic: Guardar como Consulta y Criterio Jurídico en BibliotecaJuridica
                var btnCrit = wrap.querySelector('.th-btn-criterio');
                if (btnCrit) {
                    btnCrit.addEventListener('click', function () {
                        var paisDef = 'Ecuador';
                        if (Number(item.expedienteId) > 0) {
                            var expM = (DATA.expedientes || []).find(function (x) { return Number(x.id) === Number(item.expedienteId); });
                            if (expM && expM.pais) paisDef = expM.pais;
                        }
                        var txtRes = (r.resumenEjecutivo || borrador || '').trim();
                        Swal.fire({
                            title: 'Guardar en Consultas y Criterios',
                            html:
                                '<div style="text-align:left;display:grid;gap:8px;font-size:13px;">' +
                                    '<label style="font-weight:700;">Consulta formulada</label>' +
                                    '<input id="swCritCons" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="" />' +
                                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                                        '<div><label style="font-weight:700;">País</label><input id="swCritPais" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="' + esc(paisDef) + '" /></div>' +
                                        '<div><label style="font-weight:700;">Materia</label><input id="swCritMat" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="Corporativo / Legal" /></div>' +
                                    '</div>' +
                                    '<label style="font-weight:700;">Análisis y conclusión</label>' +
                                    '<textarea id="swCritConc" class="swal2-textarea" style="margin:0;width:100%;height:110px;font-size:12.5px;">' + esc(txtRes) + '</textarea>' +
                                '</div>',
                            showCancelButton: true,
                            confirmButtonText: 'Guardar Criterio',
                            cancelButtonText: 'Cancelar',
                            preConfirm: function () {
                                var c = (document.getElementById('swCritCons').value || '').trim();
                                var conc = (document.getElementById('swCritConc').value || '').trim();
                                if (!c || !conc) { Swal.showValidationMessage('Completa la consulta y conclusión.'); return false; }
                                return {
                                    consultaFormulada: c,
                                    pais: (document.getElementById('swCritPais').value || 'Ecuador').trim(),
                                    jurisdiccion: (document.getElementById('swCritPais').value || 'Ecuador').trim(),
                                    materia: (document.getElementById('swCritMat').value || 'Legal').trim(),
                                    problemaJuridico: c,
                                    analisis: conc,
                                    conclusion: conc
                                };
                            }
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !ans.value) return;
                            var fdC = new FormData();
                            fdC.append('accion', 'guardar_consulta');
                            fdC.append('payload', JSON.stringify(ans.value));
                            fetch('BibliotecaOperacion.ashx', { method: 'POST', body: fdC })
                                .then(function (resp) { return resp.json(); })
                                .then(function (d) {
                                    if (d && d.ok) {
                                        btnCrit.textContent = '✓ En Biblioteca';
                                        btnCrit.disabled = true;
                                        Swal.fire({ icon: 'success', title: 'Criterio guardado en Biblioteca', timer: 1400, showConfirmButton: false });
                                    } else {
                                        Swal.fire('Error', (d && d.mensaje) || 'No se pudo guardar el criterio.', 'error');
                                    }
                                });
                        });
                    });
                }

                // 1-clic: Crear Tarea desde cualquier respuesta
                var btnRTar = wrap.querySelector('.th-btn-resp-tarea');
                if (btnRTar) {
                    btnRTar.addEventListener('click', function () {
                        var exps = DATA.expedientes || [];
                        var defExp = Number(item.expedienteId) || 0;
                        var optsExp = '<option value="0">-- Sin expediente --</option>' + exps.map(function (e) {
                            return '<option value="' + e.id + '"' + (Number(e.id) === defExp ? ' selected' : '') + '>' + esc((e.codigo ? e.codigo + ' · ' : '') + e.titulo) + '</option>';
                        }).join('');
                        var f0 = (fechas && fechas[0]) ? fechas[0] : {};
                        var titDef = f0.obligacion || item.tituloContexto || (item.prompt || '').substring(0, 90);
                        var fecDef = (f0.fecha && /^\d{4}-\d{2}-\d{2}$/.test(f0.fecha)) ? f0.fecha : new Date(Date.now() + 7 * 86400000).toISOString().slice(0, 10);
                        Swal.fire({
                            title: 'Crear Tarea en Tareas',
                            html:
                                '<div style="text-align:left;display:grid;gap:8px;font-size:13px;">' +
                                    '<label style="font-weight:700;">Título de la tarea *</label>' +
                                    '<input id="swTarTit" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="" />' +
                                    '<label style="font-weight:700;">Expediente vinculado</label>' +
                                    '<select id="swTarExp" class="swal2-input" style="margin:0;width:100%;font-size:13px;">' + optsExp + '</select>' +
                                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                                        '<div><label style="font-weight:700;">Fecha límite</label><input type="date" id="swTarFec" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="' + fecDef + '" /></div>' +
                                        '<div><label style="font-weight:700;">Prioridad</label><select id="swTarPri" class="swal2-input" style="margin:0;width:100%;font-size:13px;"><option value="ALTA">Alta</option><option value="MEDIA" selected>Media</option><option value="BAJA">Baja</option></select></div>' +
                                    '</div>' +
                                '</div>',
                            showCancelButton: true,
                            confirmButtonText: 'Crear Tarea',
                            cancelButtonText: 'Cancelar',
                            preConfirm: function () {
                                var t = (document.getElementById('swTarTit').value || '').trim();
                                if (!t) { Swal.showValidationMessage('Escribe el título de la tarea.'); return false; }
                                return {
                                    titulo: t,
                                    expedienteId: parseInt(document.getElementById('swTarExp').value, 10) || 0,
                                    descripcion: (r.resumenEjecutivo || '').substring(0, 600),
                                    fechaLimite: document.getElementById('swTarFec').value || '',
                                    prioridad: document.getElementById('swTarPri').value || 'MEDIA'
                                };
                            }
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !ans.value) return;
                            fetch('GuardarTarea.ashx', {
                                method: 'POST',
                                headers: { 'Content-Type': 'application/json; charset=utf-8' },
                                body: JSON.stringify(ans.value)
                            }).then(function (resp) { return resp.json(); }).then(function (d) {
                                if (d && d.success) {
                                    btnRTar.textContent = '✓ Tarea creada';
                                    btnRTar.disabled = true;
                                    Swal.fire({ icon: 'success', title: 'Tarea creada', timer: 1400, showConfirmButton: false });
                                } else {
                                    Swal.fire('Error', (d && (d.error || d.mensaje)) || 'No se pudo crear la tarea.', 'error');
                                }
                            });
                        });
                    });
                }

                // 1-clic: Agendar en Calendario desde cualquier respuesta
                var btnRCal = wrap.querySelector('.th-btn-resp-cal');
                if (btnRCal) {
                    btnRCal.addEventListener('click', function () {
                        var exps = DATA.expedientes || [];
                        var defExp = Number(item.expedienteId) || 0;
                        var optsExp = '<option value="0">-- Sin expediente --</option>' + exps.map(function (e) {
                            return '<option value="' + e.id + '"' + (Number(e.id) === defExp ? ' selected' : '') + '>' + esc((e.codigo ? e.codigo + ' · ' : '') + e.titulo) + '</option>';
                        }).join('');
                        var f0 = (fechas && fechas[0]) ? fechas[0] : {};
                        var titDef = f0.obligacion || item.tituloContexto || (item.prompt || '').substring(0, 90);
                        var fecDef = (f0.fecha && /^\d{4}-\d{2}-\d{2}$/.test(f0.fecha)) ? f0.fecha : new Date(Date.now() + 86400000).toISOString().slice(0, 10);
                        Swal.fire({
                            title: 'Agendar en Calendario Legal',
                            html:
                                '<div style="text-align:left;display:grid;gap:8px;font-size:13px;">' +
                                    '<label style="font-weight:700;">Título del evento / vencimiento *</label>' +
                                    '<input id="swCalTit" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="" />' +
                                    '<label style="font-weight:700;">Expediente vinculado</label>' +
                                    '<select id="swCalExp" class="swal2-input" style="margin:0;width:100%;font-size:13px;">' + optsExp + '</select>' +
                                    '<div style="display:grid;grid-template-columns:1fr 1fr;gap:8px;">' +
                                        '<div><label style="font-weight:700;">Fecha</label><input type="date" id="swCalFec" class="swal2-input" style="margin:0;width:100%;font-size:13px;" value="' + fecDef + '" /></div>' +
                                        '<div><label style="font-weight:700;">Tipo</label><select id="swCalTipo" class="swal2-input" style="margin:0;width:100%;font-size:13px;"><option value="VENCIMIENTO">Vencimiento</option><option value="PLAZO">Plazo</option><option value="AUDIENCIA">Audiencia</option><option value="REUNION">Reunión</option></select></div>' +
                                    '</div>' +
                                '</div>',
                            showCancelButton: true,
                            confirmButtonText: 'Agendar',
                            cancelButtonText: 'Cancelar',
                            preConfirm: function () {
                                var t = (document.getElementById('swCalTit').value || '').trim();
                                var f = document.getElementById('swCalFec').value || '';
                                if (!t || !f) { Swal.showValidationMessage('Completa el título y la fecha.'); return false; }
                                return {
                                    titulo: t,
                                    fecha: f,
                                    expedienteId: document.getElementById('swCalExp').value || '0',
                                    tipoActuacion: document.getElementById('swCalTipo').value || 'VENCIMIENTO'
                                };
                            }
                        }).then(function (ans) {
                            if (!ans.isConfirmed || !ans.value) return;
                            var fdEv = new FormData();
                            fdEv.append('op', 'crear_evento_manual');
                            fdEv.append('titulo', ans.value.titulo);
                            fdEv.append('fecha', ans.value.fecha);
                            fdEv.append('expedienteId', ans.value.expedienteId);
                            fdEv.append('tipoActuacion', ans.value.tipoActuacion);
                            fetch(HANDLER, { method: 'POST', body: fdEv })
                                .then(function (resp) { return resp.json(); })
                                .then(function (d) {
                                    if (d && d.success) {
                                        btnRCal.textContent = '✓ Agendado';
                                        btnRCal.disabled = true;
                                        Swal.fire({ icon: 'success', title: 'Agendado en Calendario', timer: 1400, showConfirmButton: false });
                                    } else {
                                        Swal.fire('Error', (d && d.error) || 'No se pudo agendar.', 'error');
                                    }
                                });
                        });
                    });
                }

                return wrap;
            }

            function crearNodoUsuario(texto, hora, fileName) {
                var uDiv = document.createElement('div');
                uDiv.className = 'th-msg-user';
                var ini = document.getElementById('thRoot').getAttribute('data-user-initial') || 'U';
                var fHtml = fileName ? ('<div class="th-user-file">' + ICO.fileClip + ' ' + esc(fileName) + '</div>') : '';
                var tHtml = texto ? ('<div>' + esc(texto).replace(/\n/g, '<br/>') + '</div>') : '';
                uDiv.innerHTML =
                    '<div class="th-user-bubble">' +
                        fHtml + tHtml +
                        '<div class="th-user-meta"><span>' + esc(hora || '') + '</span>' + ICO.checks + '</div>' +
                    '</div>' +
                    '<span class="th-user-avatar" aria-hidden="true">' + esc(ini) + '</span>';
                return uDiv;
            }

            function mostrarConversacion(chatId) {
                var items = (DATA.historial || []).filter(function (x) {
                    return (x.chatId || ('msg_' + x.analisisId)) === chatId;
                }).slice().reverse();
                if (!items.length) return;

                CHAT_ID_ACTUAL = chatId;
                delete CHATS_NO_LEIDOS[chatId];
                var btnEnvC = document.getElementById('thBtnEnviar');
                if (btnEnvC) btnEnvC.disabled = Boolean(CHATS_PROCESANDO[chatId]);
                vistaChat++;
                ULTIMO_ITEM_ACTIVO = null;
                limpiarSeleccion();
                setModo('REVISAR_CONTRATO');
                cerrarHistorial();
                var main = document.getElementById('thMain');
                main.classList.remove('is-home', 'is-reviewing');
                document.getElementById('thWelcome').style.display = 'none';
                document.getElementById('thPrompt').placeholder = 'Escribe tu mensaje o consulta...';
                var thread = document.getElementById('thThread');
                thread.style.display = 'flex';
                thread.innerHTML = '';

                items.forEach(function (item) {
                    var hora = (item.fechaCreacion || '').split(' ').pop() || item.fechaCreacion || '';
                    if (item.prompt) thread.appendChild(crearNodoUsuario(item.prompt, hora, ''));
                    thread.appendChild(renderRespuestaNodo(item));
                });

                var lastItem = items[items.length - 1];
                renderContextoDrawer(lastItem);
                toggleCtxDrawer(Boolean(lastItem && (Number(lastItem.contratoId) > 0 || Number(lastItem.expedienteId) > 0)));

                var stream = document.getElementById('thStream');
                mostrarInicioRespuesta(stream, thread.lastElementChild);
            }

            function mostrarInicioRespuesta(stream, respuesta) {
                if (!respuesta) return;
                var turno = respuesta.previousElementSibling;
                var inicio = turno && turno.classList.contains('th-msg-user') ? turno : respuesta;
                requestAnimationFrame(function () {
                    if (stream.contains(inicio)) {
                        stream.scrollTop += inicio.getBoundingClientRect().top - stream.getBoundingClientRect().top - 18;
                    }
                });
            }

            function enviarConsulta() {
                var btn = document.getElementById('thBtnEnviar');
                if (btn.disabled) return;
                var vistaEnvio = vistaChat;
                var promptInp = document.getElementById('thPrompt');
                var promptTxt = (promptInp.value || '').trim();
                var arch = document.getElementById('thArchivo');
                var cId = parseInt(document.getElementById('thContrato').value, 10) || 0;
                var eId = parseInt(document.getElementById('thExpediente').value, 10) || 0;
                var bId = parseInt(document.getElementById('thBiblioteca').value, 10) || 0;

                var modo = document.getElementById('thModo').value;
                var v1 = Number(document.getElementById('thVersion1').value);
                var v2 = Number(document.getElementById('thVersion2').value);
                if (modo === 'COMPARAR_VERSIONES' && (!cId || !v1 || !v2 || v1 === v2)) {
                    Swal.fire('Comparar versiones', 'Selecciona un contrato y dos versiones distintas.', 'info');
                    return;
                }
                if (modo === 'COMPARAR_VERSIONES' && (eId || bId || ARCHIVOS_ADJUNTOS.length)) {
                    Swal.fire('Comparar versiones', 'Retira el adjunto o cualquier otro contexto para comparar las dos versiones.', 'info');
                    return;
                }

                if (!promptTxt && !ARCHIVOS_ADJUNTOS.length && !cId && !eId && !bId) {
                    promptInp.focus();
                    return;
                }

                var main = document.getElementById('thMain');
                main.classList.remove('is-home', 'is-reviewing');
                document.getElementById('thWelcome').style.display = 'none';
                promptInp.placeholder = 'Escribe tu mensaje o consulta...';
                var contextButton = document.getElementById('thBtnCtx');
                if (contextButton.getAttribute('aria-expanded') === 'true') contextButton.click();
                var thread = document.getElementById('thThread');
                thread.style.display = 'flex';
                var stream = document.getElementById('thStream');

                var nowStr = new Date().toLocaleTimeString('es-EC', { hour: '2-digit', minute: '2-digit' });
                var nombresAdj = ARCHIVOS_ADJUNTOS.map(function (x) { return x.name; }).join(', ');
                var promptEnviar = promptTxt;
                var promptVisible = promptTxt;
                if (!promptEnviar) {
                    var infoCtx = obtenerDetalleContextoActual();
                    promptVisible = infoCtx.etiqueta;
                    promptEnviar = infoCtx.instruccion;
                }
                if (promptVisible || ARCHIVOS_ADJUNTOS.length) {
                    thread.appendChild(crearNodoUsuario(promptVisible, nowStr, nombresAdj));
                }

                var typing = document.createElement('div');
                typing.className = 'th-msg-ai';
                typing.innerHTML =
                    '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis IA" />' +
                    '<div class="th-ai-body"><div class="th-ai-head"><h3 class="th-ai-title">Themis IA</h3></div>' +
                    '<div class="th-prose" style="color:var(--text-sec);">Pensando...</div></div>';
                thread.appendChild(typing);
                stream.scrollTop = stream.scrollHeight;

                var fd = new FormData();
                fd.append('op', 'analizar');
                fd.append('proveedor', 'openai');
                fd.append('chatId', CHAT_ID_ACTUAL);
                fd.append('modo', document.getElementById('thModo').value);
                fd.append('contratoId', cId);
                fd.append('versionId1', document.getElementById('thVersion1').value);
                fd.append('versionId2', document.getElementById('thVersion2').value);
                fd.append('expedienteId', eId);
                fd.append('bibliotecaId', bId);
                fd.append('instruccion', promptEnviar);
                fd.append('ocultarPii', document.getElementById('thChkPii').value === '1' ? '1' : '0');
                ARCHIVOS_ADJUNTOS.forEach(function (fAdj, idx) {
                    fd.append('archivo_' + idx, fAdj);
                });

                limpiarSeleccion();
                setModo('REVISAR_CONTRATO');
                promptInp.value = '';
                btn.disabled = true;

                try {
                    var maxId = 0;
                    (DATA.historial || []).forEach(function (h) { if ((h.analisisId || 0) > maxId) maxId = h.analisisId; });
                    localStorage.setItem('themis_pending_req', JSON.stringify({ chatId: CHAT_ID_ACTUAL || '', ultimoId: maxId, ts: Date.now() }));
                } catch (e) { }

                var chatIdEnvio = CHAT_ID_ACTUAL || '';
                if (chatIdEnvio) {
                    CHATS_PROCESANDO[chatIdEnvio] = true;
                    renderHistorial();
                }

                var pageUnloading = false;
                window.addEventListener('beforeunload', function () { pageUnloading = true; });
                fetch(HANDLER, { method: 'POST', body: fd })
                    .then(leerRespuestaThemis)
                    .then(function (res) {
                        if (chatIdEnvio) delete CHATS_PROCESANDO[chatIdEnvio];
                        try { localStorage.removeItem('themis_pending_req'); } catch (e) { }
                        if (vistaEnvio === vistaChat) btn.disabled = false;
                        if (!res.success) {
                            renderHistorial();
                            if (vistaEnvio !== vistaChat) {
                                if (window.Swal) Swal.fire({ toast: true, position: 'top-end', icon: 'warning', title: 'Error en análisis en segundo plano', text: res.error || '', timer: 3500, showConfirmButton: false });
                                return;
                            }
                            typing.innerHTML = '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis IA" /><div class="th-ai-body"><div class="th-item" style="background:var(--gold-bg);color:var(--gold-fg);">' + esc(res.error || 'No pude completar el análisis.') + '</div></div>';
                            stream.scrollTop = stream.scrollHeight;
                            return;
                        }
                        var nuevo = {
                            chatId: res.chatId,
                            analisisId: res.analisisId,
                            expedienteId: res.expedienteId || eId,
                            contratoId: res.contratoId || cId,
                            modo: res.modo,
                            tituloContexto: res.tituloContexto,
                            prompt: promptVisible,
                            modelo: res.modelo,
                            estadoRevision: res.estadoRevision,
                            fechaCreacion: res.fechaCreacion || nowStr,
                            resultado: res.resultado
                        };
                        DATA.historial.unshift(nuevo);
                        if (vistaEnvio !== vistaChat) {
                            CHATS_NO_LEIDOS[res.chatId] = true;
                            renderHistorial();
                            if (window.Swal) {
                                Swal.fire({
                                    toast: true,
                                    position: 'top-end',
                                    icon: 'success',
                                    title: 'Themis IA terminó tu consulta',
                                    text: res.tituloContexto || 'Haz clic en el chat con punto verde para verla.',
                                    timer: 4500,
                                    showConfirmButton: false
                                });
                            }
                            return;
                        }
                        CHAT_ID_ACTUAL = res.chatId;

                        var nodo = renderRespuestaNodo(nuevo);
                        if (typing.parentNode) typing.parentNode.replaceChild(nodo, typing);
                        else thread.appendChild(nodo);
                        mostrarInicioRespuesta(stream, nodo);

                        renderContextoDrawer(nuevo);
                        toggleCtxDrawer(Number(nuevo.contratoId) > 0 || Number(nuevo.expedienteId) > 0);
                        renderHistorial();
                    })
                    .catch(function (err) {
                        if (chatIdEnvio) delete CHATS_PROCESANDO[chatIdEnvio];
                        if (!pageUnloading) {
                            try { localStorage.removeItem('themis_pending_req'); } catch (e) { }
                        }
                        if (vistaEnvio === vistaChat) btn.disabled = false;
                        renderHistorial();
                        if (vistaEnvio !== vistaChat) return;
                        typing.innerHTML = '<img src="' + AVATAR_URL + '" class="th-avatar-sm" alt="Themis IA" /><div class="th-ai-body"><div class="th-item" style="background:var(--red-bg);color:var(--red-fg);">Error de conexión: ' + esc(err.message || 'No fue posible consultar a Themis IA') + '</div></div>';
                        stream.scrollTop = stream.scrollHeight;
                    });
            }

            document.getElementById('thBtnEnviar').addEventListener('click', enviarConsulta);
            document.querySelectorAll('#thWelcome [data-mode]').forEach(function (shortcut) {
                shortcut.addEventListener('click', function (event) {
                    event.stopPropagation();
                    var mode = shortcut.getAttribute('data-mode');
                    var opt = modoMenu.querySelector('[data-val="' + mode + '"]');
                    if (opt) opt.click();
                    if (shortcut.hasAttribute('data-attach')) {
                        document.getElementById('thBtnAttach').click();
                        return;
                    }
                    var contextButton = document.getElementById('thBtnCtx');
                    if (contextButton.getAttribute('aria-expanded') !== 'true') contextButton.click();
                    var tabBtn = document.querySelector('#thCtxTabs [data-tab="' + shortcut.getAttribute('data-context') + '"]');
                    if (tabBtn) tabBtn.click();
                    document.getElementById('thCtxSearch').focus();
                });
            });
            document.getElementById('thPrompt').addEventListener('keydown', function (e) {
                if (e.key === 'Enter' && !e.shiftKey) {
                    e.preventDefault();
                    enviarConsulta();
                }
            });

            var thRootEl = document.getElementById('thRoot');
            var btnToggleRail = document.getElementById('thBtnToggleRail');
            var btnFull = document.getElementById('thBtnFull');
            function cerrarHistorial() {
                thRootEl.classList.add('rail-hidden');
                btnToggleRail.setAttribute('aria-expanded', 'false');
            }
            btnToggleRail.addEventListener('click', function (e) {
                e.stopPropagation();
                var hidden = thRootEl.classList.toggle('rail-hidden');
                btnToggleRail.setAttribute('aria-expanded', String(!hidden));
            });
            document.addEventListener('keydown', function (event) {
                if (event.key === 'Escape' && !thRootEl.classList.contains('rail-hidden')) {
                    cerrarHistorial();
                    btnToggleRail.focus();
                }
            });
            if (btnFull && thRootEl) {
                btnFull.addEventListener('click', function () {
                    thRootEl.classList.toggle('is-fullscreen');
                    var st = document.getElementById('thStream');
                    if (st) requestAnimationFrame(function () { st.scrollTop = st.scrollHeight; });
                });
                document.addEventListener('keydown', function (e) {
                    if (e.key === 'Escape' && thRootEl.classList.contains('is-fullscreen')) {
                        thRootEl.classList.remove('is-fullscreen');
                    }
                });
            }

            function normTxt(s) {
                return String(s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '');
            }

            (function initUnifiedContextPicker() {
                var searchInp = document.getElementById('thCtxSearch');
                var menu = document.getElementById('thCtxMenu');
                var list = document.getElementById('thCtxList');
                var chips = document.getElementById('thCtxChips');
                var tabsWrap = document.getElementById('thCtxTabs');
                var selE = document.getElementById('thExpediente');
                var selC = document.getElementById('thContrato');
                var selB = document.getElementById('thBiblioteca');
                if (!searchInp || !menu || !list || !chips || !selE || !selC || !selB) return;

                var activeTab = 'CTR';

                function seleccionarTab(tab) {
                    activeTab = tab;
                    Array.prototype.forEach.call(tabsWrap.querySelectorAll('.th-ctx-tab'), function (b) {
                        b.classList.toggle('active', b.getAttribute('data-tab') === tab);
                    });
                    var ph = { CTR: 'Buscar contrato...', EXP: 'Buscar expediente...', BIB: 'Buscar norma o criterio...' };
                    searchInp.placeholder = ph[tab] || 'Buscar...';
                }

                document.querySelectorAll('.th-modo-opt').forEach(function (o) {
                    o.addEventListener('click', function () {
                        var m = o.getAttribute('data-val');
                        if (m === 'REVISAR_CONTRATO' || m === 'COMPARAR_VERSIONES') seleccionarTab('CTR');
                        else if (m === 'BORRADOR_BIBLIOTECA') seleccionarTab('BIB');
                        else seleccionarTab('EXP');
                    });
                });

                function setVal(sel, val) {
                    sel.value = val;
                    sel.dispatchEvent(new Event('change', { bubbles: true }));
                    renderChips();
                }

                function renderChips() {
                    chips.innerHTML = '';
                    var items = [
                        { sel: selC, lbl: 'Contrato' },
                        { sel: selE, lbl: 'Expediente' },
                        { sel: selB, lbl: 'Biblioteca' }
                    ];
                    items.forEach(function (it) {
                        if (!it.sel.value || it.sel.value === '0') return;
                        var opt = it.sel.options[it.sel.selectedIndex];
                        var txt = opt ? opt.textContent : '';
                        var chip = document.createElement('span');
                        chip.className = 'th-ctx-chip';
                        chip.innerHTML = '<span title="' + esc(txt) + '">' + esc(it.lbl) + ': ' + esc(txt) + '</span>' +
                            '<button type="button" class="th-ctx-chip-x" title="Quitar">' + ICO.trash + '</button>';
                        chip.querySelector('.th-ctx-chip-x').addEventListener('click', function () { setVal(it.sel, '0'); });
                        chips.appendChild(chip);
                    });
                }

                function recolectarOpciones() {
                    var arr = [];
                    function pushFrom(sel) {
                        Array.prototype.forEach.call(sel.options, function (opt) {
                            if (!opt.value || opt.value === '0') return;
                            arr.push({ sel: sel, val: opt.value, txt: opt.textContent || '' });
                        });
                    }
                    if (activeTab === 'EXP') pushFrom(selE);
                    else if (activeTab === 'CTR') pushFrom(selC);
                    else pushFrom(selB);
                    return arr;
                }

                function renderLista() {
                    var q = normTxt(searchInp.value.trim());
                    var opts = recolectarOpciones().filter(function (o) { return !q || normTxt(o.txt).indexOf(q) !== -1; });
                    list.innerHTML = '';
                    var seccion = { CTR: 'contratos', EXP: 'expedientes', BIB: 'biblioteca' }[activeTab];
                    var estado = estadoCatalogo[seccion];
                    if (estado !== 'listo' || !opts.length) {
                        var aviso = document.createElement('div');
                        aviso.className = 'th-sel-empty';
                        aviso.textContent = estado === 'cargando' || !estado ? 'Cargando ' + seccion + '…' :
                            (estado !== 'listo' ? estado : (q ? 'Sin coincidencias' : 'No hay registros en este catálogo.'));
                        list.appendChild(aviso);
                        if (estado && estado !== 'cargando' && estado !== 'listo') {
                            var reintentar = document.createElement('button');
                            reintentar.type = 'button';
                            reintentar.className = 'th-sel-opt';
                            reintentar.textContent = 'Reintentar';
                            reintentar.addEventListener('click', function () { cargarOpciones(seccion); renderLista(); });
                            list.appendChild(reintentar);
                        }
                        return;
                    }
                    opts.slice(0, 60).forEach(function (o) {
                        var b = document.createElement('button');
                        b.type = 'button';
                        b.className = 'th-sel-opt' + (o.sel.value === o.val ? ' active' : '');
                        b.textContent = o.txt;
                        b.addEventListener('click', function () {
                            setVal(o.sel, o.val);
                            searchInp.value = '';
                            menu.style.display = 'none';
                        });
                        list.appendChild(b);
                    });
                }

                document.addEventListener('themis-catalogo', function () {
                    if (menu.style.display === 'block') renderLista();
                    renderContextoDrawer(ULTIMO_ITEM_ACTIVO);
                });

                tabsWrap.addEventListener('click', function (e) {
                    var t = e.target.closest('.th-ctx-tab');
                    if (!t) return;
                    e.stopPropagation();
                    seleccionarTab(t.getAttribute('data-tab') || 'CTR');
                    renderLista();
                    searchInp.focus();
                });

                searchInp.addEventListener('focus', function () { renderLista(); menu.style.display = 'block'; });
                searchInp.addEventListener('input', function () { renderLista(); menu.style.display = 'block'; });
                searchInp.addEventListener('click', function (e) { e.stopPropagation(); });
                searchInp.addEventListener('keydown', function (e) { if (e.key === 'Escape') { menu.style.display = 'none'; searchInp.blur(); } });
                menu.addEventListener('click', function (e) { e.stopPropagation(); });
                document.addEventListener('click', function () { menu.style.display = 'none'; });

                [selE, selC, selB].forEach(function (s) {
                    s.addEventListener('change', renderChips);
                    if (window.MutationObserver) {
                        new MutationObserver(function () {
                            renderChips();
                            if (menu.style.display === 'block') renderLista();
                        }).observe(s, { childList: true });
                    }
                });
                renderChips();
            })();

            cargarCatalogos();
        })();
    </script>
</asp:Content>
