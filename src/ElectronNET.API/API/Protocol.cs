using ElectronNET.API.Entities;
using ElectronNET.API.Serialization;
using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading.Tasks;

namespace ElectronNET.API
{
    /// <summary>
    /// Register handlers for custom URL schemes using Electron's protocol module.
    /// </summary>
    public sealed class Protocol
    {
        private static readonly object _syncRoot = new object();
        private static Protocol _instance;
        private readonly ConcurrentDictionary<string, Func<ProtocolRequest, Task<ProtocolResponse>>> _handlers = new ConcurrentDictionary<string, Func<ProtocolRequest, Task<ProtocolResponse>>>(StringComparer.OrdinalIgnoreCase);
        private readonly ConcurrentDictionary<string, Action<JsonElement>> _listeners = new ConcurrentDictionary<string, Action<JsonElement>>(StringComparer.OrdinalIgnoreCase);

        internal Protocol() { }

        internal static Protocol Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_syncRoot)
                    {
                        if (_instance == null) _instance = new Protocol();
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Registers an asynchronous request handler for a scheme (for example, "app").
        /// Call this before creating windows that navigate to the scheme.
        /// </summary>
        /// <remarks>
        /// Electron's protocol.registerSchemesAsPrivileged must run before app readiness.
        /// Electron.NET's socket bridge starts after readiness, so privileged-scheme
        /// registration must be performed in the host's custom_main.js onStartup hook.
        /// </remarks>
        public Task<bool> HandleAsync(string scheme, Func<ProtocolRequest, Task<ProtocolResponse>> handler)
        {
            var normalizedScheme = NormalizeScheme(scheme);
            if (handler == null) throw new ArgumentNullException(nameof(handler));
            if (!_handlers.TryAdd(normalizedScheme, handler))
                throw new InvalidOperationException($"A protocol handler for '{normalizedScheme}' is already registered.");

            Action<JsonElement> listener = payload => _ = DispatchRequestAsync(normalizedScheme, payload);
            _listeners[normalizedScheme] = listener;
            BridgeConnector.Socket.On<JsonElement>(RequestEventName(normalizedScheme), listener);

            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = "protocol-handle-completed" + requestId;
            BridgeConnector.Socket.Once<bool>(responseEvent, result =>
            {
                if (!result)
                {
                    BridgeConnector.Socket.Off(RequestEventName(normalizedScheme));
                    _listeners.TryRemove(normalizedScheme, out _);
                    _handlers.TryRemove(normalizedScheme, out _);
                }
                completion.TrySetResult(result);
            });
            BridgeConnector.Socket.Emit("protocol-handle", normalizedScheme, requestId);
            AddTimeout(completion, "register protocol handler", responseEvent, () =>
            {
                BridgeConnector.Socket.Off(RequestEventName(normalizedScheme));
                _listeners.TryRemove(normalizedScheme, out _);
                _handlers.TryRemove(normalizedScheme, out _);
            });
            return completion.Task;
        }

        /// <summary>Unregisters a previously registered custom scheme handler.</summary>
        public Task<bool> UnhandleAsync(string scheme)
        {
            var normalizedScheme = NormalizeScheme(scheme);
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = "protocol-unhandle-completed" + requestId;
            BridgeConnector.Socket.Once<bool>(responseEvent, result =>
            {
                if (result)
                {
                    BridgeConnector.Socket.Off(RequestEventName(normalizedScheme));
                    _listeners.TryRemove(normalizedScheme, out _);
                    _handlers.TryRemove(normalizedScheme, out _);
                }
                completion.TrySetResult(result);
            });
            BridgeConnector.Socket.Emit("protocol-unhandle", normalizedScheme, requestId);
            AddTimeout(completion, "unregister protocol handler", responseEvent);
            return completion.Task;
        }

        /// <summary>Checks whether Electron has a handler registered for the given scheme.</summary>
        public Task<bool> IsProtocolHandledAsync(string scheme)
        {
            var normalizedScheme = NormalizeScheme(scheme);
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = "protocol-isProtocolHandled-completed" + requestId;
            BridgeConnector.Socket.Once<bool>(responseEvent, result => { completion.TrySetResult(result); });
            BridgeConnector.Socket.Emit("protocol-isProtocolHandled", normalizedScheme, requestId);
            AddTimeout(completion, "query protocol handler", responseEvent);
            return completion.Task;
        }

        private async Task DispatchRequestAsync(string scheme, JsonElement payload)
        {
            ProtocolRequestEnvelope envelope = null;
            try
            {
                envelope = payload.Deserialize<ProtocolRequestEnvelope>(ElectronJson.Options);
                if (envelope == null || string.IsNullOrWhiteSpace(envelope.RequestId)) return;

                var handler = _handlers.TryGetValue(scheme, out var registeredHandler) ? registeredHandler : null;
                var response = handler == null
                    ? new ProtocolResponse { StatusCode = 404, Body = "Not Found" }
                    : await handler(envelope.Request).ConfigureAwait(false);

                BridgeConnector.Socket.Emit(ResponseEventName(envelope.RequestId), response ?? new ProtocolResponse { StatusCode = 204 });
            }
            catch (Exception exception)
            {
                if (!string.IsNullOrWhiteSpace(envelope?.RequestId))
                {
                    BridgeConnector.Socket.Emit(ResponseEventName(envelope.RequestId), new ProtocolResponse
                    {
                        StatusCode = 500,
                        Headers = new System.Collections.Generic.Dictionary<string, string> { ["content-type"] = "text/plain; charset=utf-8" },
                        Body = exception.Message
                    });
                }
            }
        }

        private static string NormalizeScheme(string scheme)
        {
            if (string.IsNullOrWhiteSpace(scheme)) throw new ArgumentException("A non-empty URL scheme is required.", nameof(scheme));
            var value = scheme.Trim().TrimEnd(':').ToLowerInvariant();
            if (!Uri.CheckSchemeName(value)) throw new ArgumentException($"'{scheme}' is not a valid URL scheme.", nameof(scheme));
            return value;
        }

        private static string RequestEventName(string scheme) => "protocol-request-" + scheme;
        private static string ResponseEventName(string requestId) => "protocol-response-" + requestId;

        private static void AddTimeout(TaskCompletionSource<bool> completion, string operation, string responseEvent, Action onTimeout = null)
        {
            _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ =>
            {
                if (completion.TrySetException(new TimeoutException($"Timed out while attempting to {operation}.")))
                {
                    BridgeConnector.Socket.Off(responseEvent);
                    onTimeout?.Invoke();
                }
            }, TaskScheduler.Default);
        }

        private sealed class ProtocolRequestEnvelope
        {
            public ProtocolRequestEnvelope() { }

            public string RequestId { get; set; }
            public ProtocolRequest Request { get; set; }
        }
    }
}
