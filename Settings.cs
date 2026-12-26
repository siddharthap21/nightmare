using System;
using System.Globalization;
using System.IO;
using System.Linq;

namespace Nightmare
{
    /// <summary>
    /// Shortcuts and the last dim level, kept as key=value lines in %LOCALAPPDATA%\Nightmare\settings.cfg.
    /// </summary>
    public sealed class Settings
    {
        public const double MinRememberedDim = 5;
        private const string LastDimName = "LastDim";

        private static readonly string FilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nightmare", "settings.cfg");

        public readonly Hotkey Toggle = new Hotkey(1, "Toggle", "On / off", "Ctrl + Alt + D");
        public readonly Hotkey Darker = new Hotkey(2, "Darker", "Darker", "Ctrl + Alt + Down");
        public readonly Hotkey Brighter = new Hotkey(3, "Brighter", "Brighter", "Ctrl + Alt + Up");
        public readonly Hotkey Window = new Hotkey(4, "Window", "Show / hide", "Ctrl + Alt + W");
        public readonly Hotkey Quit = new Hotkey(5, "Quit", "Quit", "Ctrl + Alt + S");
        public readonly Hotkey[] Hotkeys;

        /// <summary>The level that switching on returns to.</summary>
        public double LastDim = 40;

        private Settings()
        {
            Hotkeys = new[] { Toggle, Darker, Brighter, Window, Quit };
        }

        public static Settings Load()
        {
            var settings = new Settings();
            try
            {
                if (!File.Exists(FilePath)) return settings;

                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int split = line.IndexOf('=');
                    if (split <= 0) continue;
                    string name = line.Substring(0, split).Trim();
                    string value = line.Substring(split + 1).Trim();

                    double dim;
                    if (name == LastDimName)
                    {
                        if (double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out dim) && dim >= MinRememberedDim)
                            settings.LastDim = dim;
                        continue;
                    }

                    Hotkey hotkey = settings.Hotkeys.FirstOrDefault(h => h.ConfigName == name);
                    if (hotkey != null) hotkey.Parse(value);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return settings;
        }

        /// <summary>Returns false if the file could not be written.</summary>
        public bool Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                File.WriteAllLines(FilePath, Hotkeys
                    .Select(h => h.ConfigName + "=" + h)
                    .Concat(new[] { LastDimName + "=" + LastDim.ToString(CultureInfo.InvariantCulture) }));
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
