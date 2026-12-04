"use strict";
const electron_1 = require("electron");
module.exports = (socket) => {
    socket.on("crashReporter-start", (options, requestId) => {
        try {
            electron_1.crashReporter.start(options);
            socket.emit("crashReporter-start-completed" + requestId, true);
        }
        catch (error) {
            console.error("Electron.NET crashReporter.start failed:", error);
            socket.emit("crashReporter-start-completed" + requestId, false);
        }
    });
    const respond = (method, requestId, operation) => {
        try {
            socket.emit(`crashReporter-${method}-completed${requestId}`, {
                result: operation(),
            });
        }
        catch (error) {
            socket.emit(`crashReporter-${method}-completed${requestId}`, {
                error: error instanceof Error ? error.message : String(error),
            });
        }
    };
    socket.on("crashReporter-getLastCrashReport", (requestId) => respond("getLastCrashReport", requestId, () => electron_1.crashReporter.getLastCrashReport()));
    socket.on("crashReporter-getUploadedReports", (requestId) => respond("getUploadedReports", requestId, () => electron_1.crashReporter.getUploadedReports()));
    socket.on("crashReporter-getUploadToServer", (requestId) => respond("getUploadToServer", requestId, () => electron_1.crashReporter.getUploadToServer()));
    socket.on("crashReporter-getParameters", (requestId) => respond("getParameters", requestId, () => electron_1.crashReporter.getParameters()));
    const mutate = (method, operation) => {
        try {
            operation();
        }
        catch (error) {
            console.error(`Electron.NET crashReporter.${method} failed:`, error);
        }
    };
    socket.on("crashReporter-setUploadToServer", (uploadToServer) => mutate("setUploadToServer", () => electron_1.crashReporter.setUploadToServer(uploadToServer)));
    socket.on("crashReporter-addExtraParameter", (key, value) => mutate("addExtraParameter", () => electron_1.crashReporter.addExtraParameter(key, value)));
    socket.on("crashReporter-removeExtraParameter", (key) => mutate("removeExtraParameter", () => electron_1.crashReporter.removeExtraParameter(key)));
};
