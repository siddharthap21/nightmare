using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Input;

namespace Nightmare
{
    /// <summary>
    /// One global shortcut: what it does, the keys assigned to it, and the text shown for it.
    /// </summary>
    public sealed class Hotkey : INotifyPropertyChanged
    {
        private readonly string _defaultKeys;
        private string _display;

        public Hotkey(int id, string configName, string label, string defaultKeys)
        {
            Id = id;
            ConfigName = configName;
            Label = label;
            _defaultKeys = defaultKeys;
            Reset();
        }

        public int Id { get; private set; }
        public string ConfigName { get; private set; }
        public string Label { get; private set; }
        public ModifierKeys Modifiers { get; private set; }
        public Key Key { get; private set; }

        /// <summary>Text shown in the UI. Differs from the assigned keys only while recording.</summary>
        public string Display
        {
            get { return _display; }
            set
            {
                _display = value;
                var handler = PropertyChanged;
                if (handler != null) handler(this, new PropertyChangedEventArgs("Display"));
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public void Assign(ModifierKeys modifiers, Key key)
        {
            Modifiers = key == Key.None ? ModifierKeys.None : modifiers;
            Key = key;
            Display = ToString();
        }

        public void Clear()
        {
            Assign(ModifierKeys.None, Key.None);
        }

        public void Reset()
        {
            Parse(_defaultKeys);
        }

        /// <summary>Reads text such as "Ctrl + Alt + D". Anything unrecognised leaves the shortcut empty.</summary>
        public void Parse(string text)
        {
            var modifiers = ModifierKeys.None;
            var key = Key.None;

            foreach (string token in text.Split(new[] { '+', ' ' }, StringSplitOptions.RemoveEmptyEntries))
            {
                switch (token.ToLowerInvariant())
                {
                    case "ctrl": modifiers |= ModifierKeys.Control; break;
                    case "alt": modifiers |= ModifierKeys.Alt; break;
                    case "shift": modifiers |= ModifierKeys.Shift; break;
                    case "win": modifiers |= ModifierKeys.Windows; break;
                    default: key = ParseKey(token); break;
                }
            }

            Assign(modifiers, key);
        }

        public override string ToString()
        {
            return Key == Key.None ? "None" : ModifierText(Modifiers) + KeyText(Key);
        }

        /// <summary>Formats modifiers with a trailing separator, for example "Ctrl + Alt + ".</summary>
        public static string ModifierText(ModifierKeys modifiers)
        {
            var parts = new List<string>();
            if (modifiers.HasFlag(ModifierKeys.Control)) parts.Add("Ctrl + ");
            if (modifiers.HasFlag(ModifierKeys.Alt)) parts.Add("Alt + ");
            if (modifiers.HasFlag(ModifierKeys.Shift)) parts.Add("Shift + ");
            if (modifiers.HasFlag(ModifierKeys.Windows)) parts.Add("Win + ");
            return string.Concat(parts);
        }

        private static string KeyText(Key key)
        {
            if (key >= Key.D0 && key <= Key.D9) return ((int)(key - Key.D0)).ToString();
            if (key >= Key.NumPad0 && key <= Key.NumPad9) return "Num" + (int)(key - Key.NumPad0);
            if (key == Key.Return) return "Enter";
            return key.ToString();
        }

        private static Key ParseKey(string token)
        {
            if (token.Length == 1 && char.IsDigit(token[0])) return Key.D0 + (token[0] - '0');
            if (token.Length == 4 && token.StartsWith("Num", StringComparison.OrdinalIgnoreCase) && char.IsDigit(token[3]))
                return Key.NumPad0 + (token[3] - '0');
            if (token.Equals("Enter", StringComparison.OrdinalIgnoreCase)) return Key.Return;

            Key key;
            return Enum.TryParse(token, true, out key) ? key : Key.None;
        }
    }
}
