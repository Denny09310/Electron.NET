"use strict";
const electron_1 = require("electron");
let electronSocket;
module.exports = (socket) => {
    electronSocket = socket;
    const activeMessageBoxControllers = new Map();
    const cancelledMessageBoxes = new Set();
    socket.on("abort-showMessageBox", (guid) => {
        const controller = activeMessageBoxControllers.get(guid);
        if (controller) {
            controller.abort();
        }
        else {
            // Socket events are ordered, but retain an early cancellation defensively in
            // case an abort arrives before the show request is dispatched.
            cancelledMessageBoxes.add(guid);
            setTimeout(() => cancelledMessageBoxes.delete(guid), 30000);
        }
    });
    socket.on("showMessageBox", async (windowId, options, guid, cancellable = false) => {
        const controller = new AbortController();
        if (cancellable) {
            activeMessageBoxControllers.set(guid, controller);
            if (cancelledMessageBoxes.delete(guid))
                controller.abort();
        }
        try {
            const dialogOptions = cancellable
                ? { ...options, signal: controller.signal }
                : options;
            const window = typeof windowId === "number"
                ? electron_1.BrowserWindow.fromId(windowId)
                : undefined;
            const messageBoxReturnValue = window
                ? await electron_1.dialog.showMessageBox(window, dialogOptions)
                : await electron_1.dialog.showMessageBox(dialogOptions);
            electronSocket.emit("showMessageBoxComplete" + guid, [
                messageBoxReturnValue.response,
                messageBoxReturnValue.checkboxChecked,
            ]);
        }
        catch (error) {
            console.error("Electron.NET showMessageBox failed:", error);
            electronSocket.emit("showMessageBoxComplete" + guid, [0, false]);
        }
        finally {
            activeMessageBoxControllers.delete(guid);
        }
    });
    socket.on("showOpenDialog", async (windowId, options, guid) => {
        try {
            const window = typeof windowId === "number" ? electron_1.BrowserWindow.fromId(windowId) : undefined;
            const result = window
                ? await electron_1.dialog.showOpenDialog(window, options)
                : await electron_1.dialog.showOpenDialog(options);
            electronSocket.emit("showOpenDialogComplete" + guid, result);
        }
        catch (error) {
            console.error("Electron.NET showOpenDialog failed:", error);
            electronSocket.emit("showOpenDialogComplete" + guid, {
                canceled: true,
                filePaths: [],
                bookmarks: [],
            });
        }
    });
    socket.on("showSaveDialog", async (windowId, options, guid) => {
        try {
            const window = typeof windowId === "number" ? electron_1.BrowserWindow.fromId(windowId) : undefined;
            const result = window
                ? await electron_1.dialog.showSaveDialog(window, options)
                : await electron_1.dialog.showSaveDialog(options);
            electronSocket.emit("showSaveDialogComplete" + guid, result);
        }
        catch (error) {
            console.error("Electron.NET showSaveDialog failed:", error);
            electronSocket.emit("showSaveDialogComplete" + guid, {
                canceled: true,
                filePath: "",
            });
        }
    });
    socket.on("showErrorBox", (title, content) => {
        electron_1.dialog.showErrorBox(title, content);
    });
    socket.on("showCertificateTrustDialog", async (browserWindow, options, guid) => {
        const window = electron_1.BrowserWindow.fromId(browserWindow.id);
        await electron_1.dialog.showCertificateTrustDialog(window, options);
        electronSocket.emit("showCertificateTrustDialogComplete" + guid);
    });
};
