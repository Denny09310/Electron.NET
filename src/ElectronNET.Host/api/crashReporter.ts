import type { Socket } from "net";
import { crashReporter } from "electron";

export = (socket: Socket) => {
  socket.on("crashReporter-start", (options, requestId) => {
    try {
      crashReporter.start(options);
      socket.emit("crashReporter-start-completed" + requestId, true);
    } catch (error) {
      console.error("Electron.NET crashReporter.start failed:", error);
      socket.emit("crashReporter-start-completed" + requestId, false);
    }
  });

  const respond = (method: string, requestId: string, operation: () => unknown) => {
    try {
      socket.emit(`crashReporter-${method}-completed${requestId}`, {
        result: operation(),
      });
    } catch (error) {
      socket.emit(`crashReporter-${method}-completed${requestId}`, {
        error: error instanceof Error ? error.message : String(error),
      });
    }
  };

  socket.on("crashReporter-getLastCrashReport", (requestId) =>
    respond("getLastCrashReport", requestId, () => crashReporter.getLastCrashReport()),
  );

  socket.on("crashReporter-getUploadedReports", (requestId) =>
    respond("getUploadedReports", requestId, () => crashReporter.getUploadedReports()),
  );

  socket.on("crashReporter-getUploadToServer", (requestId) =>
    respond("getUploadToServer", requestId, () => crashReporter.getUploadToServer()),
  );

  socket.on("crashReporter-getParameters", (requestId) =>
    respond("getParameters", requestId, () => crashReporter.getParameters()),
  );

  const mutate = (method: string, operation: () => void) => {
    try {
      operation();
    } catch (error) {
      console.error(`Electron.NET crashReporter.${method} failed:`, error);
    }
  };

  socket.on("crashReporter-setUploadToServer", (uploadToServer: boolean) =>
    mutate("setUploadToServer", () => crashReporter.setUploadToServer(uploadToServer)),
  );

  socket.on("crashReporter-addExtraParameter", (key: string, value: string) =>
    mutate("addExtraParameter", () => crashReporter.addExtraParameter(key, value)),
  );

  socket.on("crashReporter-removeExtraParameter", (key: string) =>
    mutate("removeExtraParameter", () => crashReporter.removeExtraParameter(key)),
  );
};
