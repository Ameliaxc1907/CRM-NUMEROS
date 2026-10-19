"use strict";
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const root = path.join(__dirname, "..");
const read = file => fs.readFileSync(path.join(root, "Scripts", file), "utf8");
const master = [...fs.readFileSync(path.join(root, "Site1.Master"), "utf8").matchAll(/<script\b[^>]*>([\s\S]*?)<\/script>/g)]
    .find(match => match[1].includes("window.crmTomarCasoDevuelto ="))[1];
const flush = () => new Promise(resolve => setImmediate(resolve));

function page({ saved = new Map(), clock = { now: 100000 }, pathname = "/Inicio", returnVersion = "1", renewalKey = "101|202610|3" } = {}) {
    const timers = new Map(), events = new Map(), observers = [];
    let focused = 0, timerId = 0, blocked = false;
    let response = { Version: returnVersion, Html: returnVersion === "0" ? "" : "devueltas actualizado", PuedeHistorial: true };
    function modal(attributes = {}) {
        return {
            style: { display: "none" }, isConnected: true,
            getAttribute: key => attributes[key] || null,
            setAttribute: (key, value) => { attributes[key] = value; },
            removeAttribute: key => { delete attributes[key]; },
            querySelector: () => ({ focus: () => focused++ }),
            addEventListener() {}, focus() {}
        };
    }
    const elements = {
        crmRenovacionesModal: modal({ "data-alert-key": renewalKey }),
        crmSignatureModal: modal(),
        "crm-return-alert-host": { innerHTML: "devueltas + renovaciones" },
        crmHistorialModal: { hidden: true }
    };
    if (returnVersion !== "0") elements.crmReturnModal = modal({ "data-alert-key": returnVersion });
    let html = "aviso anterior";
    elements["crm-return-current-alerts"] = {
        get innerHTML() { return html; },
        set innerHTML(value) {
            html = value;
            if (value) elements.crmReturnModal = modal({ "data-alert-key": response.Version });
            else delete elements.crmReturnModal;
        }
    };
    const document = {
        readyState: "loading", activeElement: null, hidden: false,
        getElementById: id => elements[id] || null,
        querySelectorAll: () => [], createElement: () => modal(),
        body: { appendChild: element => { elements[element.id] = element; } },
        addEventListener: (event, callback) => {
            if (!events.has(event)) events.set(event, []);
            events.get(event).push(callback);
        }
    };
    const setTimeout = (callback, delay) => {
        timers.set(++timerId, { callback, at: clock.now + delay });
        return timerId;
    };
    const window = { getComputedStyle: element => element.style, location: { pathname, search: "" }, crmRevisionVentasEndpoint: "/RevisionVentas.ashx" };
    const storage = action => { if (blocked) throw new Error("Almacenamiento bloqueado"); return action(); };
    const sandbox = vm.createContext({
        window, document, URLSearchParams, Date: { now: () => clock.now },
        sessionStorage: {
            getItem: key => storage(() => saved.get(key) || null),
            setItem: (key, value) => storage(() => saved.set(key, String(value))),
            removeItem: key => storage(() => saved.delete(key)),
            get length() { return saved.size; }, key: index => [...saved.keys()][index]
        },
        MutationObserver: class { constructor(callback) { observers.push(callback); } observe() {} },
        setTimeout, clearTimeout: id => timers.delete(id),
        fetch: async () => ({ ok: true, status: 200, json: async () => response })
    });
    return {
        saved, clock, elements, window, get focused() { return focused; },
        run: file => vm.runInContext(read(file), sandbox),
        runMaster: () => vm.runInContext(master, sandbox),
        ready() { document.readyState = "complete"; (events.get("DOMContentLoaded") || []).forEach(callback => callback()); },
        notify: () => observers.forEach(callback => callback()),
        blockStorage: () => { blocked = true; },
        respond(version) { response = { Version: version, Html: version === "0" ? "" : "devueltas actualizado", PuedeHistorial: true }; },
        advance(milliseconds) {
            clock.now += milliseconds;
            [...timers.entries()].filter(([, timer]) => timer.at <= clock.now).sort((a, b) => a[1].at - b[1].at).forEach(([id, timer]) => {
                if (timers.delete(id)) timer.callback();
            });
        }
    };
}

async function main() {
    const renewal = page();
    renewal.elements.crmReturnModal.style.display = "flex";
    renewal.run("renovaciones.js"); renewal.ready(); renewal.advance(0);
    assert.equal(renewal.elements.crmRenovacionesModal.style.display, "none", "Esperar al aviso de devueltas sin cerrarlo");
    assert.equal(renewal.elements.crmReturnModal.style.display, "flex");
    renewal.elements.crmReturnModal.style.display = "none"; renewal.notify();
    assert.equal(renewal.elements.crmRenovacionesModal.style.display, "flex", "Mostrar renovaciones después de devueltas");
    renewal.notify(); assert.equal(renewal.focused, 1, "No duplicar la apertura ni mover el foco repetidamente");
    renewal.window.crmRenovacionesAvisoCerrar(); renewal.notify();
    assert.equal(renewal.elements.crmRenovacionesModal.style.display, "none", "Recordar luego cierra la ventana");
    renewal.advance(5000);

    const destination = page({ saved: renewal.saved, clock: renewal.clock, pathname: "/GestionTributaria/Renovaciones.aspx", returnVersion: "0" });
    destination.run("renovaciones.js"); destination.ready(); destination.advance(0);
    assert.equal(destination.elements.crmRenovacionesModal.style.display, "none", "Gestionar no repite renovaciones al navegar");
    destination.advance(54999);
    assert.equal(destination.elements.crmRenovacionesModal.style.display, "none", "La recarga conserva el tiempo restante del recordatorio");
    destination.advance(1);
    assert.equal(destination.elements.crmRenovacionesModal.style.display, "flex", "La navegación no desactiva recordatorios futuros");
    destination.window.crmRenovacionesAvisoCerrar(); destination.advance(60000);
    assert.equal(destination.elements.crmRenovacionesModal.style.display, "flex", "Recordar otra vez mientras siga pendiente");
    destination.elements.crmSignatureModal.style.display = "flex"; destination.notify();
    assert.equal(destination.elements.crmRenovacionesModal.style.display, "none", "Respetar otras alertas prioritarias");
    destination.elements.crmSignatureModal.style.display = "none"; destination.notify();
    destination.window.crmRenovacionesAvisoCerrar();
    const changedRenewals = page({ saved: destination.saved, clock: destination.clock, renewalKey: "101|202610|4", returnVersion: "0" });
    changedRenewals.run("renovaciones.js"); changedRenewals.ready(); changedRenewals.advance(0);
    assert.equal(changedRenewals.elements.crmRenovacionesModal.style.display, "flex", "Un cambio de pendientes puede avisarse inmediatamente");
    changedRenewals.blockStorage(); changedRenewals.window.crmRenovacionesAvisoCerrar(); changedRenewals.notify();
    assert.equal(changedRenewals.elements.crmRenovacionesModal.style.display, "none", "Cerrar funciona con almacenamiento bloqueado");
    changedRenewals.advance(60000);
    assert.equal(changedRenewals.elements.crmRenovacionesModal.style.display, "flex", "El recordatorio funciona también sin almacenamiento");

    const returned = page();
    returned.runMaster(); returned.run("revision-ventas.js"); returned.ready(); await flush();
    assert.equal(returned.elements.crmReturnModal.style.display, "flex", "Mostrar la devolución pendiente");
    assert.equal(returned.elements["crm-return-current-alerts"].innerHTML, "devueltas actualizado");
    assert.equal(returned.elements["crm-return-alert-host"].innerHTML, "devueltas + renovaciones", "Refrescar devueltas conserva renovaciones");
    returned.window.crmTomarCasoDevuelto("/GestionTributaria/PrincipalFlujo.aspx?devueltos=1");
    returned.advance(50);
    assert.equal(returned.window.location.href, "/GestionTributaria/PrincipalFlujo.aspx?devueltos=1", "Conservar la navegación de Gestionar");
    const managed = page({ saved: returned.saved, clock: returned.clock, pathname: "/GestionTributaria/PrincipalFlujo.aspx" });
    managed.runMaster(); managed.run("revision-ventas.js"); managed.ready(); await flush();
    assert.equal(managed.elements.crmReturnModal.style.display, "none", "Gestionar no repite la devolución en la página destino ni al refrescar sus avisos");
    managed.advance(59949); await flush();
    assert.equal(managed.elements.crmReturnModal.style.display, "none", "Respetar el plazo original tras navegar");
    managed.advance(1); await flush();
    assert.equal(managed.elements.crmReturnModal.style.display, "flex", "Recordar la devolución al vencer el plazo");
    managed.window.crmCerrarAvisoDevuelto(); managed.advance(60000); await flush();
    assert.equal(managed.elements.crmReturnModal.style.display, "flex", "Cerrar permite recordatorios sucesivos");
    managed.window.crmCerrarAvisoDevuelto(); managed.respond("2"); managed.advance(250); await flush();
    assert.equal(managed.elements.crmReturnModal.style.display, "flex", "Una devolución nueva se muestra sin esperar al recordatorio anterior");
    managed.window.crmCerrarAvisoDevuelto(); managed.respond("0"); managed.advance(250); await flush();
    managed.advance(60000); await flush();
    assert.equal(managed.elements.crmReturnModal, undefined, "La gestión resuelta deja de generar recordatorios");

    const quick = page({ saved: new Map([["crm_devuelto_version", "anterior"]]) });
    quick.runMaster(); quick.run("revision-ventas.js"); quick.ready();
    quick.window.crmTomarCasoDevuelto("/GestionTributaria/PrincipalFlujo.aspx?devueltos=1");
    const quickDestination = page({ saved: quick.saved, clock: quick.clock, pathname: "/GestionTributaria/PrincipalFlujo.aspx" });
    quickDestination.runMaster(); quickDestination.run("revision-ventas.js"); quickDestination.ready(); await flush();
    assert.equal(quickDestination.elements.crmReturnModal.style.display, "none", "Gestionar antes de la respuesta inicial tampoco duplica el aviso");
    console.log("Alertas verificadas: navegación sin duplicados, recordatorios sucesivos, cambios de pendientes, resolución, prioridad y almacenamiento bloqueado. Sin navegador, red ni SQL.");
}
main().catch(error => { console.error(error); process.exitCode = 1; });
