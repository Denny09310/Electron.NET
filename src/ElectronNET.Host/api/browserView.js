"use strict";
Object.defineProperty(exports, "__esModule", { value: true });
exports.browserViewMediateService = exports.browserViewApi = void 0;
const electron_1 = require("electron");
const browserViews = (global["browserViews"] =
    global["browserViews"] || []);
const proxyToCredentialsMap = (global["proxyToCredentialsMap"] = global["proxyToCredentialsMap"] || []);
let browserView;
let electronSocket;
const browserViewApi = (socket) => {
    electronSocket = socket;
    socket.on("createBrowserView", (options) => {
        options = options || {};
        // Match Electron's secure renderer defaults while preserving explicit overrides.
        options = {
            ...options,
            webPreferences: {
                nodeIntegration: false,
                contextIsolation: true,
                ...(options.webPreferences || {}),
            },
        };
        browserView = new electron_1.BrowserView(options);
        browserView["id"] = browserViews.length + 1;
        if (options.proxy) {
            browserView.webContents.session.setProxy({ proxyRules: options.proxy });
        }
        if (options.proxy && options.proxyCredentials) {
            proxyToCredentialsMap[options.proxy] = options.proxyCredentials;
        }
        browserViews.push(browserView);
        electronSocket.emit("BrowserViewCreated", browserView["id"]);
    });
    socket.on("browserView-bounds", (id) => {
        const bounds = getBrowserViewById(id).getBounds();
        electronSocket.emit("browserView-bounds-completed", bounds);
    });
    socket.on("browserView-bounds-set", (id, bounds) => {
        getBrowserViewById(id).setBounds(bounds);
    });
    socket.on("browserView-setAutoResize", (id, options) => {
        getBrowserViewById(id).setAutoResize(options);
    });
    socket.on("browserView-setBackgroundColor", (id, color) => {
        getBrowserViewById(id).setBackgroundColor(color);
    });
};
exports.browserViewApi = browserViewApi;
const browserViewMediateService = (browserViewId) => {
    return getBrowserViewById(browserViewId);
};
exports.browserViewMediateService = browserViewMediateService;
function getBrowserViewById(id) {
    for (let index = 0; index < browserViews.length; index++) {
        const browserViewItem = browserViews[index];
        if (browserViewItem["id"] === id) {
            return browserViewItem;
        }
    }
}
//# sourceMappingURL=browserView.js.map
