// Optional browser checks. Start the verification server on 5198 and a disposable
// headless Chromium instance with --remote-debugging-port=9227 before running.
import assert from "node:assert/strict";

const targets = await fetch("http://127.0.0.1:9227/json/list").then(r => r.json());
const socket = new WebSocket(targets.find(target => target.type === "page").webSocketDebuggerUrl);
await new Promise((resolve, reject) => { socket.onopen = resolve; socket.onerror = reject; });
let nextId = 0;
const pending = new Map();
socket.onmessage = ({ data }) => {
    const message = JSON.parse(data);
    if (message.id) pending.get(message.id)?.(message);
};
async function command(method, params = {}) {
    const id = ++nextId;
    const reply = new Promise(resolve => pending.set(id, resolve));
    socket.send(JSON.stringify({ id, method, params }));
    const message = await reply;
    pending.delete(id);
    assert.ok(!message.error, JSON.stringify(message.error));
    return message.result;
}
async function evaluate(expression) {
    const response = await command("Runtime.evaluate", { expression, returnByValue: true });
    assert.ok(!response.exceptionDetails, JSON.stringify(response.exceptionDetails));
    return response.result.value;
}
try {
    await command("Emulation.setDeviceMetricsOverride", { width: 390, height: 844, deviceScaleFactor: 1, mobile: true });
    await command("Page.navigate", { url: "http://127.0.0.1:5198/Identity/Account/Register" });
    for (let attempt = 0; attempt < 100; attempt++) {
        if (await evaluate('document.readyState === "complete" && !!document.querySelector("#Input_Email")')) break;
        await new Promise(resolve => setTimeout(resolve, 100));
    }
    assert.equal(await evaluate("document.querySelector('h1').textContent.trim()"), "Create an account");
    assert.ok(await evaluate("document.documentElement.scrollWidth <= innerWidth"));
    assert.ok(await evaluate("document.querySelector('#Input_Email').labels.length"));
    assert.equal(await evaluate("document.querySelector('form input[type=email]').checkValidity()"), false);
    assert.ok(await evaluate("Boolean(window.jQuery?.validator?.unobtrusive)"));
    await evaluate("document.querySelector('.navbar-toggler').click()");
    assert.equal(await evaluate("document.querySelector('.navbar-toggler').getAttribute('aria-expanded')"), "true");
    console.log("PASS narrow viewport, labeled input, client validation and mobile navigation");
} finally {
    socket.close();
}
