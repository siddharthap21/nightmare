using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Nightmare
{
    /// <summary>
    /// The whole UI: a dim level, a slider and a list of shortcuts, plus the tray icon.
    /// </summary>
    public partial class MainWindow : Window
    {
        private const double HotkeyStep = 5;

        private readonly ScreenDimmer _dimmer = new ScreenDimmer();
        private readonly Settings _settings = Settings.Load();
        private Forms.NotifyIcon _tray;
        private IntPtr _handle;
        private Hotkey _recording;

        public MainWindow()
        {
            InitializeComponent();
            ShortcutList.ItemsSource = _settings.Hotkeys;
            CreateTrayIcon();
            Loaded += (s, e) => DimSlider.Focus();
            Deactivated += (s, e) => CancelRecording();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            _handle = new WindowInteropHelper(this).Handle;
            HwndSource.FromHwnd(_handle).AddHook(OnWindowMessage);
            RegisterHotkeys();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);
            UnregisterHotkeys();
            _settings.Save();
            _dimmer.Dispose();
            _tray.Dispose();
        }

        #region Dimming

        private void DimSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            double dim = e.NewValue;
            if (dim >= Settings.MinRememberedDim) _settings.LastDim = dim;

            LevelText.Text = dim.ToString("0");
            LevelCaption.Text = dim > 0 ? "% dimmed" : "off";
            ShowProblem(_dimmer.SetDim(dim) ? null : "Windows didn't allow the screen to be dimmed.");
        }

        private void Toggle_Click(object sender, RoutedEventArgs e) { ToggleDim(); }

        private void Reset_Click(object sender, RoutedEventArgs e) { DimSlider.Value = 0; }

        private void ToggleDim()
        {
            DimSlider.Value = DimSlider.Value > 0 ? 0 : _settings.LastDim;
        }

        #endregion

        #region Window and tray

        private void CreateTrayIcon()
        {
            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Open", null, (s, e) => ShowFromTray());
            menu.Items.Add("Reset", null, (s, e) => DimSlider.Value = 0);
            menu.Items.Add("Quit", null, (s, e) => Close());

            using (var stream = Application.GetResourceStream(new Uri("pack://application:,,,/icon.ico")).Stream)
            {
                _tray = new Forms.NotifyIcon
                {
                    Icon = new Drawing.Icon(stream, Forms.SystemInformation.SmallIconSize),
                    Text = "Nightmare",
                    ContextMenuStrip = menu,
                    Visible = true
                };
            }
            _tray.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left) ShowFromTray();
            };
        }

        public void ShowFromTray()
        {
            Show();
            WindowState = WindowState.Normal;
            Activate();
        }

        private void Window_Drag(object sender, MouseButtonEventArgs e) { DragMove(); }

        private void Hide_Click(object sender, RoutedEventArgs e) { Hide(); }

        private void Quit_Click(object sender, RoutedEventArgs e) { Close(); }

        /// <summary>Shows a message at the bottom of the window, or removes it when given null.</summary>
        private void ShowProblem(string message)
        {
            ProblemText.Text = message;
            ProblemText.Visibility = message == null ? Visibility.Collapsed : Visibility.Visible;
        }

        #endregion

        #region Shortcuts

        private void ShowShortcuts_Click(object sender, RoutedEventArgs e)
        {
            DimmerView.Visibility = Visibility.Collapsed;
            ShortcutsView.Visibility = Visibility.Visible;
            BackButton.Focus();
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            ShortcutsView.Visibility = Visibility.Collapsed;
            DimmerView.Visibility = Visibility.Visible;
            DimSlider.Focus();
        }

        private void RestoreDefaults_Click(object sender, RoutedEventArgs e)
        {
            foreach (Hotkey hotkey in _settings.Hotkeys) hotkey.Reset();
            ApplyShortcuts();
        }

        private void Record_Click(object sender, RoutedEventArgs e)
        {
            CancelRecording();
            // Release the shortcuts so that pressing a current one records it instead of running it.
            UnregisterHotkeys();
            ShowProblem(null);
            _recording = (Hotkey)((FrameworkElement)sender).DataContext;
            _recording.Display = "Press keys";
        }

        private void CancelRecording()
        {
            if (_recording == null) return;
            _recording.Display = _recording.ToString();
            _recording = null;
            RegisterHotkeys();
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            CancelRecording();
            base.OnPreviewMouseDown(e);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (_recording == null)
            {
                base.OnPreviewKeyDown(e);
                return;
            }

            e.Handled = true;
            if (e.IsRepeat) return;

            Key key = e.Key == Key.System ? e.SystemKey : e.Key;
            ModifierKeys modifiers = Keyboard.Modifiers;

            if (key == Key.Escape && modifiers == ModifierKeys.None)
            {
                CancelRecording();
            }
            else if ((key == Key.Back || key == Key.Delete) && modifiers == ModifierKeys.None)
            {
                _recording.Clear();
                FinishRecording();
            }
            else if (IsModifier(key))
            {
                _recording.Display = Hotkey.ModifierText(modifiers) + "...";
            }
            else if ((modifiers & ~ModifierKeys.Shift) == ModifierKeys.None && !(key >= Key.F1 && key <= Key.F24))
            {
                // A bare letter would stop working for typing in every other app.
                ShowProblem("Include Ctrl, Alt or Win, or use a function key.");
            }
            else
            {
                _recording.Assign(modifiers, key);
                FinishRecording();
            }
        }

        private void FinishRecording()
        {
            _recording = null;
            ApplyShortcuts();
        }

        private void ApplyShortcuts()
        {
            RegisterHotkeys();
            if (!_settings.Save()) ShowProblem("Couldn't save your shortcuts. They'll last until you quit.");
        }

        private static bool IsModifier(Key key)
        {
            return key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt || key == Key.RightAlt
                || key == Key.LeftShift || key == Key.RightShift || key == Key.LWin || key == Key.RWin;
        }

        private void RegisterHotkeys()
        {
            const uint noRepeat = 0x4000;
            UnregisterHotkeys();

            var taken = new List<string>();
            foreach (Hotkey hotkey in _settings.Hotkeys.Where(h => h.Key != Key.None))
            {
                // WPF's ModifierKeys values match the Win32 MOD_* flags.
                if (!RegisterHotKey(_handle, hotkey.Id, (uint)hotkey.Modifiers | noRepeat, (uint)KeyInterop.VirtualKeyFromKey(hotkey.Key)))
                    taken.Add(hotkey.ToString());
            }
            ShowProblem(taken.Count == 0 ? null : "Already in use: " + string.Join(", ", taken));
        }

        private void UnregisterHotkeys()
        {
            foreach (Hotkey hotkey in _settings.Hotkeys) UnregisterHotKey(_handle, hotkey.Id);
        }

        private IntPtr OnWindowMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            const int hotkeyPressed = 0x0312;
            if (message != hotkeyPressed) return IntPtr.Zero;

            handled = true;
            int id = wParam.ToInt32();
            if (id == _settings.Toggle.Id) ToggleDim();
            else if (id == _settings.Darker.Id) DimSlider.Value += HotkeyStep;
            else if (id == _settings.Brighter.Id) DimSlider.Value -= HotkeyStep;
            else if (id == _settings.Quit.Id) Close();
            else if (id == _settings.Window.Id)
            {
                if (IsVisible && WindowState != WindowState.Minimized) Hide();
                else ShowFromTray();
            }
            return IntPtr.Zero;
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint virtualKey);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr window, int id);

        #endregion
    }
}
