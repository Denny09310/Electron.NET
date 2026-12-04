"use strict";
const crypto_1 = require("crypto");
const electron_1 = require("electron");
module.exports = (socket) => {
    socket.on("protocol-handle", async (scheme, requestId) => {
        try {
            await electron_1.protocol.handle(scheme, async (request) => {
                const protocolRequestId = (0, crypto_1.randomUUID)();
                const responseEvent = `protocol-response-${protocolRequestId}`;
                let completed = false;
                const responsePromise = new Promise((resolve) => {
                    const responseListener = (response) => {
                        if (completed)
                            return;
                        completed = true;
                        clearTimeout(timeout);
                        resolve(response !== null && response !== void 0 ? response : { statusCode: 204 });
                    };
                    const timeout = setTimeout(() => {
                        if (completed)
                            return;
                        completed = true;
                        socket.off(responseEvent, responseListener);
                        resolve({
                            statusCode: 504,
                            headers: { "content-type": "text/plain; charset=utf-8" },
                            body: "The .NET protocol handler did not respond in time.",
                        });
                    }, 30000);
                    socket.once(responseEvent, responseListener);
                });
                const bodyBase64 = request.method === "GET" || request.method === "HEAD"
                    ? undefined
                    : Buffer.from(await request.arrayBuffer()).toString("base64");
                socket.emit(`protocol-request-${scheme}`, {
                    requestId: protocolRequestId,
                    request: {
                        url: request.url,
                        method: request.method,
                        headers: Object.fromEntries(request.headers.entries()),
                        bodyBase64,
                    },
                });
                const response = await responsePromise;
                const statusCode = Number.isInteger(response.statusCode)
                    ? response.statusCode
                    : 200;
                const body = response.bodyBase64
                    ? Buffer.from(response.bodyBase64, "base64")
                    : Buffer.from(response.body !== null && response.body !== void 0 ? response.body : "", "utf8");
                const noBodyStatus = [204, 205, 304].includes(statusCode);
                return new Response(noBodyStatus || body.length === 0 ? null : body, {
                    status: statusCode >= 200 && statusCode <= 599 ? statusCode : 500,
                    statusText: response.statusText,
                    headers: response.headers !== null && response.headers !== void 0 ? response.headers : {},
                });
            });
            socket.emit("protocol-handle-completed" + requestId, true);
        }
        catch (error) {
            console.error(`Electron.NET failed to register protocol '${scheme}':`, error);
            socket.emit("protocol-handle-completed" + requestId, false);
        }
    });
    socket.on("protocol-unhandle", async (scheme, requestId) => {
        try {
            await electron_1.protocol.unhandle(scheme);
            socket.emit("protocol-unhandle-completed" + requestId, true);
        }
        catch (error) {
            console.error(`Electron.NET failed to unregister protocol '${scheme}':`, error);
            socket.emit("protocol-unhandle-completed" + requestId, false);
        }
    });
    socket.on("protocol-isProtocolHandled", async (scheme, requestId) => {
        try {
            socket.emit("protocol-isProtocolHandled-completed" + requestId, await electron_1.protocol.isProtocolHandled(scheme));
        }
        catch (error) {
            console.error(`Electron.NET could not query protocol '${scheme}':`, error);
            socket.emit("protocol-isProtocolHandled-completed" + requestId, false);
        }
    });
};
