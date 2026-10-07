const fs = require('fs');
const path = require('path');
const vm = require('vm');
const assert = require('assert');

const page = fs.readFileSync(path.join(__dirname, '../PaginasUsuarios/CambiarPassword.aspx'), 'utf8');
const scripts = [...page.matchAll(/<script>([\s\S]*?)<\/script>/g)];
const script = scripts[scripts.length - 1][1].replace(/<%=\s*(\w+)\.ClientID\s*%>/g, '$1');
function input() {
    return {
        type: 'password', value: '', attributes: {}, listeners: {}, validity: '', reports: 0,
        setAttribute(name, value) { this.attributes[name] = value; },
        addEventListener(name, listener) { this.listeners[name] = listener; },
        setCustomValidity(value) { this.validity = value; },
        reportValidity() { this.reports++; }
    };
}
const inputs = [input(), input(), input()];
const buttons = inputs.map((field) => ({
    parentElement: { querySelector: () => field },
    attributes: { 'aria-label': 'Mostrar contraseña', 'aria-pressed': 'false' }, listeners: {},
    getAttribute(name) { return this.attributes[name]; },
    setAttribute(name, value) { this.attributes[name] = value; },
    addEventListener(name, listener) { this.listeners[name] = listener; }
}));
const form = { listeners: {}, querySelectorAll: () => buttons, addEventListener(name, listener) { this.listeners[name] = listener; } };
const message = { hidden: true };
const elements = { PasswordForm: form, PasswordNueva: inputs[1], PasswordConfirmacion: inputs[2], 'password-mismatch': message };
vm.runInNewContext(script, { document: { getElementById: (id) => elements[id] } });

assert.strictEqual((page.match(/TextMode="Password"/g) || []).length, 3);
assert.strictEqual((page.match(/class="password-eye"/g) || []).length, 3);
inputs.forEach((field, index) => {
    field.value = 'valor-de-prueba';
    buttons[index].listeners.click();
    assert.strictEqual(field.type, 'text');
    assert.strictEqual(field.value, 'valor-de-prueba');
    assert.strictEqual(buttons[index].attributes['aria-pressed'], 'true');
    buttons[index].listeners.click();
    assert.strictEqual(field.type, 'password');
    assert.strictEqual(buttons[index].attributes['aria-pressed'], 'false');
});

inputs[1].value = 'valor-nuevo';
inputs[2].value = 'valor-distinto';
inputs[2].listeners.input();
assert(inputs[2].validity.length > 0);
assert.strictEqual(message.hidden, false);
let blocked = false;
form.listeners.submit({ preventDefault() { blocked = true; } });
assert(blocked);
assert.strictEqual(inputs[2].reports, 1);

inputs[2].value = inputs[1].value;
inputs[2].listeners.input();
assert.strictEqual(inputs[2].validity, '');
assert.strictEqual(message.hidden, true);
blocked = false;
form.listeners.submit({ preventDefault() { blocked = true; } });
assert.strictEqual(blocked, false);
inputs[1].value = 'otro-valor';
inputs[1].listeners.input();
assert(inputs[2].validity.length > 0);
assert.strictEqual(inputs[2].attributes['aria-invalid'], 'true');
console.log('OK: ojo independiente en los tres campos, confirmación y bloqueo de envío desigual. Script real verificado sin contraseñas guardadas.');
