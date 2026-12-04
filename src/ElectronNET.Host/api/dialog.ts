import type { Socket } from "net";
import { BrowserWindow, dialog } from "electron";

let electronSocket: Socket;

export = (socket: Socket) => {
  electronSocket = socket;
  const activeMessageBoxControllers = new Map<string, AbortController>();
  const cancelledMessageBoxes = new Set<string>();

  socket.on("abort-showMessageBox", (guid: string) => {
    const controller = activeMessageBoxControllers.get(guid);
    if (controller) {
      controller.abort();
    } else {
      // Socket events are ordered, but retain an early cancellation defensively in
      // case an abort arrives before the show request is dispatched.
      cancelledMessageBoxes.add(guid);
      setTimeout(() => cancelledMessageBoxes.delete(guid), 30000);
    }
  });

  socket.on(
    "showMessageBox",
    async (windowId: number | null, options, guid: string, cancellable = false) => {
      const controller = new AbortController();
      if (cancellable) {
        activeMessageBoxControllers.set(guid, controller);
        if (cancelledMessageBoxes.delete(guid)) controller.abort();
      }

      try {
        const dialogOptions = cancellable
          ? { ...options, signal: controller.signal }
          : options;
        const window = typeof windowId === "number"
          ? BrowserWindow.fromId(windowId)
          : undefined;
        const messageBoxReturnValue = window
          ? await dialog.showMessageBox(window, dialogOptions)
          : await dialog.showMessageBox(dialogOptions);

        electronSocket.emit("showMessageBoxComplete" + guid, [
          messageBoxReturnValue.response,
          messageBoxReturnValue.checkboxChecked,
        ]);
      } catch (error) {
        console.error("Electron.NET showMessageBox failed:", error);
        electronSocket.emit("showMessageBoxComplete" + guid, [0, false]);
      } finally {
        activeMessageBoxControllers.delete(guid);
      }
    },
  );

  socket.on("showOpenDialog", async (windowId: number | null, options, guid) => {
    try {
      const window = typeof windowId === "number" ? BrowserWindow.fromId(windowId) : undefined;
      const result = window
        ? await dialog.showOpenDialog(window, options)
        : await dialog.showOpenDialog(options);
      electronSocket.emit("showOpenDialogComplete" + guid, result);
    } catch (error) {
      console.error("Electron.NET showOpenDialog failed:", error);
      electronSocket.emit("showOpenDialogComplete" + guid, {
        canceled: true,
        filePaths: [],
        bookmarks: [],
      });
    }
  });

  socket.on("showSaveDialog", async (windowId: number | null, options, guid) => {
    try {
      const window = typeof windowId === "number" ? BrowserWindow.fromId(windowId) : undefined;
      const result = window
        ? await dialog.showSaveDialog(window, options)
        : await dialog.showSaveDialog(options);
      electronSocket.emit("showSaveDialogComplete" + guid, result);
    } catch (error) {
      console.error("Electron.NET showSaveDialog failed:", error);
      electronSocket.emit("showSaveDialogComplete" + guid, {
        canceled: true,
        filePath: "",
      });
    }
  });

  socket.on("showErrorBox", (title, content) => {
    dialog.showErrorBox(title, content);
  });

  socket.on(
    "showCertificateTrustDialog",
    async (browserWindow, options, guid) => {
      const window = BrowserWindow.fromId(browserWindow.id);
      await dialog.showCertificateTrustDialog(window, options);

      electronSocket.emit("showCertificateTrustDialogComplete" + guid);
    },
  );
};
