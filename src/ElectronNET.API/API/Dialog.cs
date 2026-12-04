using ElectronNET.API.Entities;
using ElectronNET.API.Serialization;
using System;
using System.Runtime.Versioning;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace ElectronNET.API
{
    /// <summary>
    /// Display native system dialogs for opening and saving files, alerting, etc.
    /// </summary>
    public sealed class Dialog
    {
        private static Dialog _dialog;
        private static object _syncRoot = new object();

        internal Dialog()
        {
        }

        internal static Dialog Instance
        {
            get
            {
                if (_dialog == null)
                {
                    lock (_syncRoot)
                    {
                        if (_dialog == null)
                        {
                            _dialog = new Dialog();
                        }
                    }
                }

                return _dialog;
            }
        }

        /// <summary>
        /// Note: On Windows and Linux an open dialog can not be both a file selector
        /// and a directory selector, so if you set properties to ['openFile', 'openDirectory']
        /// on these platforms, a directory selector will be shown.
        /// </summary>
        /// <param name="browserWindow">The browserWindow argument allows the dialog to attach itself to a parent window, making it modal.</param>
        /// <param name="options"></param>
        /// <summary>
        /// Shows an open dialog and returns the complete Electron result, including the
        /// cancellation state and macOS security-scoped bookmarks.
        /// </summary>
        public Task<OpenDialogReturnValue> ShowOpenDialogAsync(BrowserWindow browserWindow, OpenDialogOptions options)
        {
            return ShowOpenDialogAsync(browserWindow?.Id, options);
        }

        /// <summary>Shows an open dialog without attaching it to a parent window.</summary>
        public Task<OpenDialogReturnValue> ShowOpenDialogAsync(OpenDialogOptions options)
        {
            return ShowOpenDialogAsync((int?)null, options);
        }

        private Task<OpenDialogReturnValue> ShowOpenDialogAsync(int? browserWindowId, OpenDialogOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var completion = new TaskCompletionSource<OpenDialogReturnValue>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = "showOpenDialogComplete" + requestId;
            BridgeConnector.Socket.Once<JsonElement>(responseEvent, payload =>
            {
                try
                {
                    completion.TrySetResult(payload.Deserialize<OpenDialogReturnValue>(ElectronJson.Options));
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            });
            BridgeConnector.Socket.Emit("showOpenDialog", browserWindowId, options, requestId);
            _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ =>
            {
                if (completion.TrySetException(new TimeoutException("Timed out while displaying the open dialog.")))
                    BridgeConnector.Socket.Off(responseEvent);
            }, TaskScheduler.Default);
            return completion.Task;
        }

        /// <summary>
        /// Shows a save dialog and returns the complete Electron result, including the
        /// cancellation state and macOS security-scoped bookmark.
        /// </summary>
        public Task<SaveDialogReturnValue> ShowSaveDialogAsync(BrowserWindow browserWindow, SaveDialogOptions options)
        {
            return ShowSaveDialogAsync(browserWindow?.Id, options);
        }

        /// <summary>Shows a save dialog without attaching it to a parent window.</summary>
        public Task<SaveDialogReturnValue> ShowSaveDialogAsync(SaveDialogOptions options)
        {
            return ShowSaveDialogAsync((int?)null, options);
        }

        private Task<SaveDialogReturnValue> ShowSaveDialogAsync(int? browserWindowId, SaveDialogOptions options)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var completion = new TaskCompletionSource<SaveDialogReturnValue>(TaskCreationOptions.RunContinuationsAsynchronously);
            var requestId = Guid.NewGuid().ToString("N");
            var responseEvent = "showSaveDialogComplete" + requestId;
            BridgeConnector.Socket.Once<JsonElement>(responseEvent, payload =>
            {
                try
                {
                    completion.TrySetResult(payload.Deserialize<SaveDialogReturnValue>(ElectronJson.Options));
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            });
            BridgeConnector.Socket.Emit("showSaveDialog", browserWindowId, options, requestId);
            _ = Task.Delay(TimeSpan.FromSeconds(30)).ContinueWith(_ =>
            {
                if (completion.TrySetException(new TimeoutException("Timed out while displaying the save dialog.")))
                    BridgeConnector.Socket.Off(responseEvent);
            }, TaskScheduler.Default);
            return completion.Task;
        }

        /// <summary>
        /// Shows a message box, it will block the process until the message box is closed.
        /// It returns the index of the clicked button. The browserWindow argument allows
        /// the dialog to attach itself to a parent window, making it modal. If a callback
        /// is passed, the dialog will not block the process.The API call will be
        /// asynchronous and the result will be passed via callback(response).
        /// </summary>
        /// <param name="message"></param>
        /// <returns>The API call will be asynchronous and the result will be passed via MessageBoxResult.</returns>
        public async Task<MessageBoxResult> ShowMessageBoxAsync(string message)
        {
            return await this.ShowMessageBoxAsync(null, new MessageBoxOptions(message)).ConfigureAwait(false);
        }

        /// <summary>
        /// Shows a message box, it will block the process until the message box is closed.
        /// It returns the index of the clicked button. The browserWindow argument allows
        /// the dialog to attach itself to a parent window, making it modal. If a callback
        /// is passed, the dialog will not block the process.The API call will be
        /// asynchronous and the result will be passed via callback(response).
        /// </summary>
        /// <param name="messageBoxOptions"></param>
        /// <returns>The API call will be asynchronous and the result will be passed via MessageBoxResult.</returns>
        public async Task<MessageBoxResult> ShowMessageBoxAsync(MessageBoxOptions messageBoxOptions)
        {
            return await this.ShowMessageBoxAsync(null, messageBoxOptions).ConfigureAwait(false);
        }

        /// <summary>
        /// Shows a message box, it will block the process until the message box is closed.
        /// It returns the index of the clicked button. If a callback
        /// is passed, the dialog will not block the process.
        /// </summary>
        /// <param name="browserWindow">The browserWindow argument allows the dialog to attach itself to a parent window, making it modal.</param>
        /// <param name="message"></param>
        /// <returns>The API call will be asynchronous and the result will be passed via MessageBoxResult.</returns>
        public async Task<MessageBoxResult> ShowMessageBoxAsync(BrowserWindow browserWindow, string message)
        {
            return await this.ShowMessageBoxAsync(browserWindow, new MessageBoxOptions(message)).ConfigureAwait(false);
        }

        /// <summary>
        /// Shows a message box, it will block the process until the message box is closed.
        /// It returns the index of the clicked button. If a callback
        /// is passed, the dialog will not block the process.
        /// </summary>
        /// <param name="browserWindow">The browserWindow argument allows the dialog to attach itself to a parent window, making it modal.</param>
        /// <param name="messageBoxOptions"></param>
        /// <returns>The API call will be asynchronous and the result will be passed via MessageBoxResult.</returns>
        public Task<MessageBoxResult> ShowMessageBoxAsync(BrowserWindow browserWindow, MessageBoxOptions messageBoxOptions)
        {
            return ShowMessageBoxAsync(browserWindow, messageBoxOptions, CancellationToken.None);
        }

        /// <summary>
        /// Shows a message box that can be cancelled using a .NET cancellation token.
        /// Cancellation is forwarded to Electron's AbortSignal option.
        /// </summary>
        /// <param name="browserWindow">Optional owner window for the modal dialog.</param>
        /// <param name="messageBoxOptions">Options for the message box.</param>
        /// <param name="cancellationToken">Token that aborts the native message box.</param>
        /// <returns>The selected button and checkbox state.</returns>
        public Task<MessageBoxResult> ShowMessageBoxAsync(BrowserWindow browserWindow, MessageBoxOptions messageBoxOptions, CancellationToken cancellationToken)
        {
            if (messageBoxOptions == null) throw new ArgumentNullException(nameof(messageBoxOptions));
            cancellationToken.ThrowIfCancellationRequested();

            var tcs = new TaskCompletionSource<MessageBoxResult>(TaskCreationOptions.RunContinuationsAsynchronously);
            var guid = Guid.NewGuid().ToString("N");
            var responseEvent = "showMessageBoxComplete" + guid;

            BridgeConnector.Socket.Once<JsonElement>(responseEvent, args =>
            {
                try
                {
                    var e = args.EnumerateArray();
                    e.MoveNext();
                    var response = e.Current.GetInt32();
                    e.MoveNext();
                    var checkbox = e.Current.GetBoolean();

                    if (cancellationToken.IsCancellationRequested)
                    {
                        tcs.TrySetCanceled(cancellationToken);
                    }
                    else
                    {
                        tcs.TrySetResult(new MessageBoxResult
                        {
                            Response = response,
                            CheckboxChecked = checkbox
                        });
                    }
                }
                catch (Exception exception)
                {
                    tcs.TrySetException(exception);
                }
            });

            BridgeConnector.Socket.Emit("showMessageBox", browserWindow?.Id, messageBoxOptions, guid, cancellationToken.CanBeCanceled);

            if (cancellationToken.CanBeCanceled)
            {
                var registration = cancellationToken.Register(() =>
                    BridgeConnector.Socket.Emit("abort-showMessageBox", guid));

                _ = tcs.Task.ContinueWith(_ => registration.Dispose(), TaskScheduler.Default);
            }

            return tcs.Task;
        }

        /// <summary>Shows a message box with cancellation support.</summary>
        public Task<MessageBoxResult> ShowMessageBoxAsync(MessageBoxOptions messageBoxOptions, CancellationToken cancellationToken)
        {
            return ShowMessageBoxAsync(null, messageBoxOptions, cancellationToken);
        }

        /// <summary>Shows a message box for the supplied message with cancellation support.</summary>
        public Task<MessageBoxResult> ShowMessageBoxAsync(string message, CancellationToken cancellationToken)
        {
            return ShowMessageBoxAsync(null, new MessageBoxOptions(message), cancellationToken);
        }

        /// <summary>
        /// Displays a modal dialog that shows an error message.
        /// 
        /// This API can be called safely before the ready event the app module emits,
        /// it is usually used to report errors in early stage of startup.If called
        /// before the app readyevent on Linux, the message will be emitted to stderr,
        /// and no GUI dialog will appear.
        /// </summary>
        /// <param name="title">The title to display in the error box.</param>
        /// <param name="content">The text content to display in the error box.</param>
        public void ShowErrorBox(string title, string content)
        {
            BridgeConnector.Socket.Emit("showErrorBox", title, content);
        }

        /// <summary>
        /// On macOS, this displays a modal dialog that shows a message and certificate information,
        /// and gives the user the option of trusting/importing the certificate. If you provide a
        /// browserWindow argument the dialog will be attached to the parent window, making it modal.
        /// </summary>
        /// <param name="options"></param>
        /// <returns></returns>
        [SupportedOSPlatform("macOS")]
        [SupportedOSPlatform("Windows")]
        public Task ShowCertificateTrustDialogAsync(CertificateTrustDialogOptions options)
        {
            return ShowCertificateTrustDialogAsync(null, options);
        }

        /// <summary>
        /// On macOS, this displays a modal dialog that shows a message and certificate information,
        /// and gives the user the option of trusting/importing the certificate. If you provide a
        /// browserWindow argument the dialog will be attached to the parent window, making it modal.
        /// </summary>
        /// <param name="browserWindow"></param>
        /// <param name="options"></param>
        /// <returns></returns>
        [SupportedOSPlatform("macOS")]
        [SupportedOSPlatform("Windows")]
        public Task ShowCertificateTrustDialogAsync(BrowserWindow browserWindow, CertificateTrustDialogOptions options)
        {
            var tcs = new TaskCompletionSource();
            string guid = Guid.NewGuid().ToString();

            BridgeConnector.Socket.Once("showCertificateTrustDialogComplete" + guid, () => tcs.SetResult());
            BridgeConnector.Socket.Emit("showCertificateTrustDialog",
                browserWindow,
                options,
                guid);

            return tcs.Task;
        }
    }
}
