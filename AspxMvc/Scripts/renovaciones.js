(function () {
    "use strict";

    var recordatorio, focoAnterior, recordarHasta = 0;

    function verificarAviso() {
        var modal = document.getElementById("crmRenovacionesModal");
        if (!modal || modal.getAttribute("data-closed") === "1") return;
        clearTimeout(recordatorio);
        if (recordarHasta > Date.now()) {
            if (modal.style.display !== "none") modal.style.display = "none";
            recordatorio = setTimeout(verificarAviso, recordarHasta - Date.now());
            return;
        }
        var prioritario = ["crmReturnModal", "crmSignatureModal"].some(function (id) {
            var otro = document.getElementById(id);
            return otro && window.getComputedStyle(otro).display !== "none";
        });
        if (prioritario) {
            if (modal.style.display !== "none") modal.style.display = "none";
            return;
        }
        if (modal.style.display === "flex") return;
        focoAnterior = document.activeElement;
        modal.style.display = "flex";
        var btnCerrar = modal.querySelector(".crm-return-close");
        if (btnCerrar) btnCerrar.focus();
    }

    window.crmRenovacionesAvisoCerrar = function () {
        var modal = document.getElementById("crmRenovacionesModal");
        if (!modal || modal.getAttribute("data-closed") === "1") return;
        recordarHasta = 0;
        try {
            sessionStorage.removeItem("crm_renovaciones_recordar_hasta_" + modal.getAttribute("data-alert-key"));
        } catch (ignore) { }
        modal.setAttribute("data-closed", "1");
        modal.style.display = "none";
        if (focoAnterior && focoAnterior.isConnected) focoAnterior.focus();
        clearTimeout(recordatorio);
        clearTimeout(recordatorio);
    };

    function iniciarAviso() {
        var modal = document.getElementById("crmRenovacionesModal");
        var host = document.getElementById("crm-return-alert-host");
        if (!modal || !host) return;
        try {
            recordarHasta = Number(sessionStorage.getItem("crm_renovaciones_recordar_hasta_" + modal.getAttribute("data-alert-key"))) || 0;
        } catch (ignore) { }
        new MutationObserver(verificarAviso).observe(host, { childList: true, subtree: true, attributes: true, attributeFilter: ["style"] });
        modal.addEventListener("click", function (event) {
            if (event.target === modal) window.crmRenovacionesAvisoCerrar();
        });
        document.addEventListener("keydown", function (event) {
            if (event.key === "Escape" && modal.style.display === "flex") window.crmRenovacionesAvisoCerrar();
        });
        setTimeout(verificarAviso, 0);
    }

    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", iniciarAviso);
    else iniciarAviso();

    window.crmRenovacionesHistorialAbrir = function () {
        var historial = document.getElementById("renHistorialDialog");
        if (historial && !historial.open) historial.showModal();
    };

    window.crmRenovacionesAbrir = function (enlace) {
        var pagina = document.querySelector(".sc-renovaciones");
        var editor = pagina && window.$find ? window.$find(pagina.getAttribute("data-editor-id")) : null;
        if (!editor) return true;

        var alto = window.innerHeight;
        var inicio = 0;
        try {
            if (window.frameElement) {
                var marco = window.frameElement.getBoundingClientRect();
                inicio = Math.max(0, -marco.top);
                alto = Math.min(alto - inicio, window.parent.innerHeight - Math.max(0, marco.top));
            }
        } catch (ignore) { }
        var ancho = Math.max(280, Math.min(1400, window.innerWidth - 32));
        var altura = Math.max(240, Math.min(900, alto - 32));
        editor.setUrl(enlace.href + (enlace.href.indexOf("?") < 0 ? "?" : "&") + "renovacionPopup=1");
        editor.setSize(ancho, altura);
        editor.show();
        editor.moveTo(Math.max(0, (window.innerWidth - ancho) / 2), (window.pageYOffset || 0) + inicio + 16);
        return false;
    };

    window.crmRenovacionesCerrar = function (editor) {
        editor.setUrl("about:blank");
        var pagina = document.querySelector(".sc-renovaciones");
        var actualizar = pagina && document.getElementById(pagina.getAttribute("data-refresh-id"));
        if (actualizar) actualizar.click();
    };
    window.crmRenovacionesIrPagina = function (paginaBaseCero) {
        var pagina = document.querySelector(".sc-renovaciones");
        if (!pagina) return false;
        var input = document.getElementById(pagina.getAttribute("data-page-input-id"));
        var boton = document.getElementById(pagina.getAttribute("data-page-btn-id"));
        if (!input || !boton) return false;
        var indice = parseInt(paginaBaseCero, 10);
        if (isNaN(indice) || indice < 0) return false;
        input.value = String(indice);
        boton.click();
        return false;
    };
}());
