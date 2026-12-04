using ElectronNET.API.Serialization;
using System;
using System.Collections.Generic;
using System.Text.Json;

namespace ElectronNET.API.Entities
{
    /// <summary>
    /// Common information provided by Electron's <c>session.webRequest</c> events.
    /// Fields that are not applicable to a particular event are left unset.
    /// </summary>
    public class WebRequestEventDetails
    {
        public int Id { get; set; }
        public string Url { get; set; }
        public string Method { get; set; }
        public int? WebContentsId { get; set; }
        public string ResourceType { get; set; }
        public string Referrer { get; set; }
        public double Timestamp { get; set; }
        public Dictionary<string, JsonElement> RequestHeaders { get; set; }
        public Dictionary<string, JsonElement> ResponseHeaders { get; set; }
        public int? StatusCode { get; set; }
        public string StatusLine { get; set; }
        public string Ip { get; set; }
        public bool? FromCache { get; set; }
        public string Error { get; set; }
        public string RedirectURL { get; set; }
        public JsonElement[] UploadData { get; set; }
    }

    /// <summary>
    /// Details supplied by Electron's <c>onBeforeRequest</c> event.
    /// </summary>
    public class OnBeforeRequestDetails : WebRequestEventDetails
    {
    }

    /// <summary>
    /// URL filter passed to a <see cref="WebRequest"/> event subscription.
    /// </summary>
    public class WebRequestFilter
    {
        public string[] Urls { get; set; }
    }

    internal sealed class WebRequestCallbackPayload<TDetails>
    {
        public WebRequestCallbackPayload() { }

        public string RequestId { get; set; }
        public TDetails Details { get; set; }
    }

    /// <summary>
    /// Provides access to Electron's session-scoped web request interception events.
    /// Electron permits one active listener per event type and session; registering an
    /// event from another wrapper for the same underlying session replaces that listener,
    /// matching Electron's own API semantics. When multiple delegates are added to the same
    /// wrapper, the filter supplied by the first delegate is used for that event subscription.
    /// </summary>
    public class WebRequest
    {
        private const string RegisterEventName = "register-webContents-session-webRequest";
        private const string UnregisterEventName = "unregister-webContents-session-webRequest";

        private readonly object _sync = new object();
        private readonly HashSet<string> _registeredMethods = new HashSet<string>();

        private Action<OnBeforeRequestDetails, Action<object>> _onBeforeRequest;
        private Action<WebRequestEventDetails, Action<object>> _onBeforeSendHeaders;
        private Action<WebRequestEventDetails> _onSendHeaders;
        private Action<WebRequestEventDetails, Action<object>> _onHeadersReceived;
        private Action<WebRequestEventDetails> _onResponseStarted;
        private Action<WebRequestEventDetails> _onBeforeRedirect;
        private Action<WebRequestEventDetails> _onCompleted;
        private Action<WebRequestEventDetails> _onErrorOccurred;

        /// <summary>
        /// Gets the Electron.NET window identifier used to resolve the underlying session.
        /// </summary>
        public int Id { get; private set; }

        internal WebRequest(int id)
        {
            Id = id;
        }

        /// <summary>
        /// Emitted before a request is made. The callback may cancel the request or
        /// redirect it by returning an object containing <c>cancel</c> and/or
        /// <c>redirectURL</c>.
        /// </summary>
        public void OnBeforeRequest(WebRequestFilter filter, Action<OnBeforeRequestDetails, Action<object>> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onBeforeRequest == null;
                _onBeforeRequest += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onBeforeRequest", filter, payload =>
                    {
                        var request = payload.Deserialize<WebRequestCallbackPayload<OnBeforeRequestDetails>>(ElectronJson.Options);
                        if (request == null) return;

                        Action<object> response = value => EmitResponse("onBeforeRequest", request.RequestId, value);
                        var handlers = _onBeforeRequest;
                        if (handlers == null) response(new { });
                        else handlers(request.Details, response);
                    });
                }
            }
        }

        /// <summary>
        /// Emitted before sending HTTP request headers. The callback can modify the headers
        /// or cancel the request.
        /// </summary>
        public void OnBeforeSendHeaders(WebRequestFilter filter, Action<WebRequestEventDetails, Action<object>> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onBeforeSendHeaders == null;
                _onBeforeSendHeaders += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onBeforeSendHeaders", filter, payload =>
                    {
                        var request = payload.Deserialize<WebRequestCallbackPayload<WebRequestEventDetails>>(ElectronJson.Options);
                        if (request == null) return;

                        Action<object> response = value => EmitResponse("onBeforeSendHeaders", request.RequestId, value);
                        var handlers = _onBeforeSendHeaders;
                        if (handlers == null) response(new { });
                        else handlers(request.Details, response);
                    });
                }
            }
        }

        /// <summary>
        /// Emitted immediately before the request headers are sent. This event is observational
        /// and does not provide a response callback.
        /// </summary>
        public void OnSendHeaders(WebRequestFilter filter, Action<WebRequestEventDetails> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onSendHeaders == null;
                _onSendHeaders += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onSendHeaders", filter, payload =>
                    {
                        var details = payload.Deserialize<WebRequestEventDetails>(ElectronJson.Options);
                        _onSendHeaders?.Invoke(details);
                    });
                }
            }
        }

        /// <summary>
        /// Emitted when response headers are available. The callback can modify the headers
        /// or cancel the request.
        /// </summary>
        public void OnHeadersReceived(WebRequestFilter filter, Action<WebRequestEventDetails, Action<object>> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onHeadersReceived == null;
                _onHeadersReceived += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onHeadersReceived", filter, payload =>
                    {
                        var request = payload.Deserialize<WebRequestCallbackPayload<WebRequestEventDetails>>(ElectronJson.Options);
                        if (request == null) return;

                        Action<object> response = value => EmitResponse("onHeadersReceived", request.RequestId, value);
                        var handlers = _onHeadersReceived;
                        if (handlers == null) response(new { });
                        else handlers(request.Details, response);
                    });
                }
            }
        }

        /// <summary>Emitted when the first byte of the response body is received.</summary>
        public void OnResponseStarted(WebRequestFilter filter, Action<WebRequestEventDetails> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onResponseStarted == null;
                _onResponseStarted += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onResponseStarted", filter, payload =>
                        _onResponseStarted?.Invoke(payload.Deserialize<WebRequestEventDetails>(ElectronJson.Options)));
                }
            }
        }

        /// <summary>Emitted when a server-initiated redirect is about to occur.</summary>
        public void OnBeforeRedirect(WebRequestFilter filter, Action<WebRequestEventDetails> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onBeforeRedirect == null;
                _onBeforeRedirect += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onBeforeRedirect", filter, payload =>
                        _onBeforeRedirect?.Invoke(payload.Deserialize<WebRequestEventDetails>(ElectronJson.Options)));
                }
            }
        }

        /// <summary>Emitted when a request has completed successfully.</summary>
        public void OnCompleted(WebRequestFilter filter, Action<WebRequestEventDetails> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onCompleted == null;
                _onCompleted += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onCompleted", filter, payload =>
                        _onCompleted?.Invoke(payload.Deserialize<WebRequestEventDetails>(ElectronJson.Options)));
                }
            }
        }

        /// <summary>Emitted when a request fails.</summary>
        public void OnErrorOccurred(WebRequestFilter filter, Action<WebRequestEventDetails> listener)
        {
            if (listener == null) throw new ArgumentNullException(nameof(listener));

            lock (_sync)
            {
                var shouldRegister = _onErrorOccurred == null;
                _onErrorOccurred += listener;
                if (shouldRegister)
                {
                    RegisterLocked("onErrorOccurred", filter, payload =>
                        _onErrorOccurred?.Invoke(payload.Deserialize<WebRequestEventDetails>(ElectronJson.Options)));
                }
            }
        }

        /// <summary>Removes an <see cref="OnBeforeRequest"/> listener.</summary>
        public void RemoveListener(Action<OnBeforeRequestDetails, Action<object>> listener)
        {
            lock (_sync)
            {
                _onBeforeRequest -= listener;
                UnregisterIfEmptyLocked("onBeforeRequest", _onBeforeRequest == null);
            }
        }

        public void RemoveOnBeforeSendHeadersListener(Action<WebRequestEventDetails, Action<object>> listener)
        {
            lock (_sync)
            {
                _onBeforeSendHeaders -= listener;
                UnregisterIfEmptyLocked("onBeforeSendHeaders", _onBeforeSendHeaders == null);
            }
        }

        public void RemoveOnHeadersReceivedListener(Action<WebRequestEventDetails, Action<object>> listener)
        {
            lock (_sync)
            {
                _onHeadersReceived -= listener;
                UnregisterIfEmptyLocked("onHeadersReceived", _onHeadersReceived == null);
            }
        }

        public void RemoveOnSendHeadersListener(Action<WebRequestEventDetails> listener)
        {
            lock (_sync)
            {
                _onSendHeaders -= listener;
                UnregisterIfEmptyLocked("onSendHeaders", _onSendHeaders == null);
            }
        }

        public void RemoveOnResponseStartedListener(Action<WebRequestEventDetails> listener)
        {
            lock (_sync)
            {
                _onResponseStarted -= listener;
                UnregisterIfEmptyLocked("onResponseStarted", _onResponseStarted == null);
            }
        }

        public void RemoveOnBeforeRedirectListener(Action<WebRequestEventDetails> listener)
        {
            lock (_sync)
            {
                _onBeforeRedirect -= listener;
                UnregisterIfEmptyLocked("onBeforeRedirect", _onBeforeRedirect == null);
            }
        }

        public void RemoveOnCompletedListener(Action<WebRequestEventDetails> listener)
        {
            lock (_sync)
            {
                _onCompleted -= listener;
                UnregisterIfEmptyLocked("onCompleted", _onCompleted == null);
            }
        }

        public void RemoveOnErrorOccurredListener(Action<WebRequestEventDetails> listener)
        {
            lock (_sync)
            {
                _onErrorOccurred -= listener;
                UnregisterIfEmptyLocked("onErrorOccurred", _onErrorOccurred == null);
            }
        }

        private void RegisterLocked(string method, WebRequestFilter filter, Action<JsonElement> handler)
        {
            if (!_registeredMethods.Add(method)) return;

            BridgeConnector.Socket.On<JsonElement>(EventName(method), handler);
            BridgeConnector.Socket.Emit(RegisterEventName, Id, method, filter);
        }

        private void UnregisterIfEmptyLocked(string method, bool isEmpty)
        {
            if (!isEmpty || !_registeredMethods.Remove(method)) return;

            BridgeConnector.Socket.Off(EventName(method));
            BridgeConnector.Socket.Emit(UnregisterEventName, Id, method);
        }

        private void EmitResponse(string method, string requestId, object response)
        {
            if (string.IsNullOrWhiteSpace(requestId)) return;

            BridgeConnector.Socket.Emit($"webContents-session-webRequest-{method}-response{Id}-{requestId}", response ?? new { });
        }

        private string EventName(string method) => $"webContents-session-webRequest-{method}{Id}";
    }
}
