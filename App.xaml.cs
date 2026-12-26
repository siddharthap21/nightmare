using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;

namespace Nightmare
{
    /// <summary>
    /// Entry point. Allows one instance and restores the screen however the app ends.
    /// </summary>
    public partial class App : Application
    {
        private Mutex _mutex;
        private EventWaitHandle _showRequest;
        private RegisteredWaitHandle _showWait;

        private void OnStartup(object sender, StartupEventArgs e)
        {
            _showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, "Nightmare_ShowWindow");
            bool isFirst;
            _mutex = new Mutex(true, "Nightmare_SingleInstance", out isFirst);
            if (!isFirst)
            {
                // Already running, perhaps hidden in the tray: ask that copy to show its window.
                AllowSetForegroundWindow(AnyProcess);
                _showRequest.Set();
                Shutdown();
                return;
            }

            DispatcherUnhandledException += (s, args) =>
            {
                ScreenDimmer.RestoreActive();
                MessageBox.Show(
                    "Something went wrong: " + args.Exception.Message + "\n\nYour screen is back to normal. Nightmare will close.",
                    "Nightmare", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
                Shutdown();
            };
            AppDomain.CurrentDomain.UnhandledException += (s, args) => ScreenDimmer.RestoreActive();
            AppDomain.CurrentDomain.ProcessExit += (s, args) => ScreenDimmer.RestoreActive();

            var window = new MainWindow();
            window.Show();
            _showWait = ThreadPool.RegisterWaitForSingleObject(_showRequest,
                (state, timedOut) => Dispatcher.BeginInvoke(new Action(window.ShowFromTray)),
                null, Timeout.Infinite, false);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            ScreenDimmer.RestoreActive();
            if (_showWait != null) _showWait.Unregister(null);
            if (_showRequest != null) _showRequest.Dispose();
            if (_mutex != null) _mutex.Dispose();
            base.OnExit(e);
        }

        private const int AnyProcess = -1;

        // Lets the running copy come to the front; Windows otherwise only allows that for the app just launched.
        [DllImport("user32.dll")]
        private static extern bool AllowSetForegroundWindow(int processId);
    }
}
