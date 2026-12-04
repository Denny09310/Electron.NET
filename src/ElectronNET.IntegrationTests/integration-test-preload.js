const { contextBridge, ipcRenderer } = require("electron");

contextBridge.exposeInMainWorld("electronTest", {
  send(channel, ...args) {
    ipcRenderer.send(channel, ...args);
  },
  sendSync(channel, ...args) {
    return ipcRenderer.sendSync(channel, ...args);
  },
  once(channel, callback) {
    ipcRenderer.once(channel, (_event, ...args) => callback(...args));
  },
  getRuntimeInfo() {
    return { execPath: process.execPath, platform: process.platform };
  },
});
