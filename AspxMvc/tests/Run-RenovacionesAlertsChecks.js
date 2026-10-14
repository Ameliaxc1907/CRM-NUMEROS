"use strict";
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const read = file => fs.readFileSync(path.join(__dirname, "..", "Scripts", file), "utf8");

async function main() {
    let now = 100000, notify, ready, focused = 0;
    const timers = [], saved = new Map();
    const modal = {
        style: { display: "none" },
        getAttribute: () => "101|202610|3",
        querySelector: () => ({ focus: () => focused++ }),
        addEventListener() {}
    };
    const returned = { style: { display: "flex" } };
    const signature = { style: { display: "none" } };
    const host = { innerHTML: "devueltas + renovaciones" };
    const elements = { crmRenovacionesModal: modal, crmReturnModal: returned, crmSignatureModal: signature, "crm-return-alert-host": host };
    const document = {
        readyState: "loading", activeElement: null,
        getElementById: id => elements[id],
        addEventListener: (event, callback) => { if (event === "DOMContentLoaded") ready = callback; }
    };
    const window = { getComputedStyle: element => element.style };
    const sandbox = {
        window, document, Date: { now: () => now },
        sessionStorage: { getItem: key => saved.get(key), setItem: (key, value) => saved.set(key, value) },
        MutationObserver: class { constructor(callback) { notify = callback; } observe() {} },
        setTimeout: (callback, delay) => { const timer = { callback, delay }; timers.push(timer); return timer; },
        clearTimeout: timer => { if (timer) timer.cancelled = true; }
    };
    vm.runInNewContext(read("renovaciones.js"), sandbox);
    ready(); timers.shift().callback();
    assert.equal(modal.style.display, "none", "Esperar al aviso existente de devueltas");
    assert.equal(returned.style.display, "flex", "Conservar el popup de devueltas");
    returned.style.display = "none"; notify();
    assert.equal(modal.style.display, "flex", "Mostrar renovaciones al cerrar devueltas");
    notify(); assert.equal(focused, 1, "No duplicar la apertura ni mover el foco repetidamente");
    window.crmRenovacionesAvisoCerrar(); notify();
    assert.equal(modal.style.display, "none", "Recordar luego cierra la ventana");
    now += 60001; timers.find(timer => timer.delay === 60000 && !timer.cancelled).callback();
    assert.equal(modal.style.display, "flex", "Recordar de nuevo sin crear otra ventana");
    signature.style.display = "flex"; notify();
    assert.equal(modal.style.display, "none", "Respetar otras alertas prioritarias");
    signature.style.display = "none"; notify();
    sandbox.sessionStorage.setItem = () => { throw new Error("Almacenamiento bloqueado"); };
    window.crmRenovacionesAvisoCerrar(); notify();
    assert.equal(modal.style.display, "none", "Cerrar también funciona con almacenamiento bloqueado");

    const updates = { innerHTML: "aviso anterior" };
    elements["crm-return-current-alerts"] = updates;
    document.hidden = false;
    document.querySelectorAll = () => [];
    window.location = { pathname: "/ServicioCliente", search: "" };
    window.crmRevisionVentasEndpoint = "/RevisionVentas.ashx";
    sandbox.URLSearchParams = URLSearchParams;
    sandbox.fetch = async () => ({ ok: true, status: 200, json: async () => ({ Version: "1", Html: "devueltas actualizado", PuedeHistorial: true }) });
    vm.runInNewContext(read("revision-ventas.js"), sandbox);
    await new Promise(resolve => setImmediate(resolve));
    assert.equal(updates.innerHTML, "devueltas actualizado", "Actualizar el aviso de devoluciones");
    assert.equal(host.innerHTML, "devueltas + renovaciones", "Conservar la franja de renovaciones al refrescar devoluciones");
    console.log("10 escenarios de convivencia, prioridad, recordatorio y actualización de alertas correctos. Sin navegador, red ni SQL.");
}
main().catch(error => { console.error(error); process.exitCode = 1; });
