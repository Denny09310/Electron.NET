import type { Socket } from "net";
import { BrowserView } from "electron";

const browserViews: BrowserView[] = (global["browserViews"] =
  global["browserViews"] || []) as BrowserView[];
const proxyToCredentialsMap: { [proxy: string]: string } = (global[
  "proxyToCredentialsMap"
] = global["proxyToCredentialsMap"] || []) as { [proxy: string]: string };

let browserView: BrowserView;
let electronSocket: Socket;

const browserViewApi = (socket: Socket) => {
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

    browserView = new BrowserView(options);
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

const browserViewMediateService = (browserViewId: number): BrowserView => {
  return getBrowserViewById(browserViewId);
};

function getBrowserViewById(id: number) {
  for (let index = 0; index < browserViews.length; index++) {
    const browserViewItem = browserViews[index];
    if (browserViewItem["id"] === id) {
      return browserViewItem;
    }
  }
}

export { browserViewApi, browserViewMediateService };
