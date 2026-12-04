using ElectronNET.API.Entities;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Text.Json;
using ElectronNET.API.Serialization;

namespace ElectronNET.API
{
    /// <summary>Collects and manages native crash reports in the Electron main process.</summary>
    public sealed class CrashReporter
    {
        private static CrashReporter _instance;
        private static readonly object _syncRoot = new object();

        internal CrashReporter() { }

        internal static CrashReporter Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (_syncRoot)
                    {
                        if (_instance == null) _instance = new CrashReporter();
                    }
                }
                return _instance;
            }
        }

        /// <summary>
        /// Starts Crashpad. Call this before creating Electron renderer processes. In
        /// Electron.NET, invoke it before WindowManager creates the application's windows.
        /// </summary>
        public Task<bool> StartAsync(CrashReporterOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var completion = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = "crashReporter-start-completed" + requestId;
            BridgeConnector.Socket.Once<bool>(responseEvent, result => { completion.TrySetResult(result); });
            BridgeConnector.Socket.Emit("crashReporter-start", options, requestId);
            AddTimeout(completion, "start the crash reporter", responseEvent);
            return completion.Task;
        }

        public Task<CrashReport> GetLastCrashReportAsync() => InvokeAsync<CrashReport>("getLastCrashReport");

        public Task<CrashReport[]> GetUploadedReportsAsync() => InvokeAsync<CrashReport[]>("getUploadedReports");

        public Task<bool> GetUploadToServerAsync() => InvokeAsync<bool>("getUploadToServer");

        public Task<Dictionary<string, string>> GetParametersAsync() => InvokeAsync<Dictionary<string, string>>("getParameters");

        public void SetUploadToServer(bool uploadToServer) => BridgeConnector.Socket.Emit("crashReporter-setUploadToServer", uploadToServer);

        public void AddExtraParameter(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A non-empty key is required.", nameof(key));
            BridgeConnector.Socket.Emit("crashReporter-addExtraParameter", key, value ?? string.Empty);
        }

        public void RemoveExtraParameter(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("A non-empty key is required.", nameof(key));
            BridgeConnector.Socket.Emit("crashReporter-removeExtraParameter", key);
        }

        private static Task<T> InvokeAsync<T>(string method)
        {
            var completion = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = $"crashReporter-{method}-completed{requestId}";
            BridgeConnector.Socket.Once<JsonElement>(responseEvent, payload =>
            {
                try
                {
                    if (payload.TryGetProperty("error", out var error) && error.ValueKind == JsonValueKind.String)
                    {
                        completion.TrySetException(new InvalidOperationException(error.GetString()));
                        return;
                    }

                    if (!payload.TryGetProperty("result", out var result))
                    {
                        completion.TrySetException(new InvalidOperationException($"Electron crashReporter.{method}() returned an invalid response."));
                        return;
                    }

                    completion.TrySetResult(result.Deserialize<T>(ElectronJson.Options));
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            });
            BridgeConnector.Socket.Emit("crashReporter-" + method, requestId);
            _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ =>
                {
                    if (completion.TrySetException(new TimeoutException($"Timed out while calling crashReporter.{method}().")))
                    {
                        BridgeConnector.Socket.Off(responseEvent);
                    }
                },
                TaskScheduler.Default);
            return completion.Task;
        }

        private static void AddTimeout(TaskCompletionSource<bool> completion, string operation, string responseEvent)
        {
            _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ =>
            {
                if (completion.TrySetException(new TimeoutException($"Timed out while attempting to {operation}.")))
                {
                    BridgeConnector.Socket.Off(responseEvent);
                }
            }, TaskScheduler.Default);
        }
    }
}
