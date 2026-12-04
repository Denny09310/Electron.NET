import { randomUUID } from "crypto";
import type { Socket } from "net";
import { protocol } from "electron";

type ProtocolResponse = {
  statusCode?: number;
  statusText?: string;
  headers?: Record<string, string>;
  body?: string;
  bodyBase64?: string;
};

export = (socket: Socket) => {
  socket.on("protocol-handle", async (scheme: string, requestId: string) => {
    try {
      await protocol.handle(scheme, async (request) => {
        const protocolRequestId = randomUUID();
        const responseEvent = `protocol-response-${protocolRequestId}`;
        let completed = false;

        const responsePromise = new Promise<ProtocolResponse>((resolve) => {
          const responseListener = (response: ProtocolResponse) => {
            if (completed) return;
            completed = true;
            clearTimeout(timeout);
            resolve(response ?? { statusCode: 204 });
          };
          const timeout = setTimeout(() => {
            if (completed) return;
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

        const bodyBase64 =
          request.method === "GET" || request.method === "HEAD"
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
          ? response.statusCode!
          : 200;
        const body = response.bodyBase64
          ? Buffer.from(response.bodyBase64, "base64")
          : Buffer.from(response.body ?? "", "utf8");
        const noBodyStatus = [204, 205, 304].includes(statusCode);

        return new Response(noBodyStatus || body.length === 0 ? null : body, {
          status: statusCode >= 200 && statusCode <= 599 ? statusCode : 500,
          statusText: response.statusText,
          headers: response.headers ?? {},
        });
      });
      socket.emit("protocol-handle-completed" + requestId, true);
    } catch (error) {
      console.error(`Electron.NET failed to register protocol '${scheme}':`, error);
      socket.emit("protocol-handle-completed" + requestId, false);
    }
  });

  socket.on("protocol-unhandle", async (scheme: string, requestId: string) => {
    try {
      await protocol.unhandle(scheme);
      socket.emit("protocol-unhandle-completed" + requestId, true);
    } catch (error) {
      console.error(`Electron.NET failed to unregister protocol '${scheme}':`, error);
      socket.emit("protocol-unhandle-completed" + requestId, false);
    }
  });

  socket.on("protocol-isProtocolHandled", async (scheme: string, requestId: string) => {
    try {
      socket.emit(
        "protocol-isProtocolHandled-completed" + requestId,
        await protocol.isProtocolHandled(scheme),
      );
    } catch (error) {
      console.error(`Electron.NET could not query protocol '${scheme}':`, error);
      socket.emit("protocol-isProtocolHandled-completed" + requestId, false);
    }
  });
};
