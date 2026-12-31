using System;
using System.IO;
using System.Xml.Linq;

namespace LockKeys
{
    /// <summary>
    /// Lightweight settings store that lives next to the installed executable.
    /// This intentionally replaces ApplicationSettingsBase so the app is a true single-file executable.
    /// </summary>
    internal sealed class AppSettings
    {
        private static readonly object SyncRoot = new object();
        private static AppSettings current;

        public static AppSettings Current
        {
            get
            {
                lock (SyncRoot)
                {
                    if (current == null)
                    {
                        current = Load();
                    }
                    return current;
                }
            }
        }

        public bool AppUsesLightTheme { get; set; }
        public bool ShowCapsLock { get; set; }
        public bool ShowScrollLock { get; set; }
        public bool ShowNumLock { get; set; }
        public int DismissTime { get; set; }
        public bool StartAtLogon { get; set; }
        public bool FirstTimeStart { get; set; }

        private AppSettings()
        {
            AppUsesLightTheme = false;
            ShowCapsLock = true;
            ShowScrollLock = true;
            ShowNumLock = true;
            DismissTime = 3000;
            StartAtLogon = false;
            FirstTimeStart = true;
        }

        private static string FilePath
        {
            get { return Path.Combine(Installer.AppDataDir, "settings.xml"); }
        }

        private static AppSettings Load()
        {
            var settings = new AppSettings();

            try
            {
                if (!File.Exists(FilePath))
                {
                    return settings;
                }

                XDocument document = XDocument.Load(FilePath);
                XElement root = document.Root;
                if (root == null)
                {
                    return settings;
                }

                settings.AppUsesLightTheme = GetBool(root, "AppUsesLightTheme", settings.AppUsesLightTheme);
                settings.ShowCapsLock = GetBool(root, "ShowCapsLock", settings.ShowCapsLock);
                settings.ShowScrollLock = GetBool(root, "ShowScrollLock", settings.ShowScrollLock);
                settings.ShowNumLock = GetBool(root, "ShowNumLock", settings.ShowNumLock);
                settings.DismissTime = ClampDismissTime(GetInt(root, "DismissTime", settings.DismissTime));
                settings.StartAtLogon = GetBool(root, "StartAtLogon", settings.StartAtLogon);
                settings.FirstTimeStart = GetBool(root, "FirstTimeStart", settings.FirstTimeStart);
            }
            catch
            {
                // A broken or unreadable settings file should never stop LockKeys from running.
                return new AppSettings();
            }

            return settings;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Installer.AppDataDir);

                var document = new XDocument(
                    new XElement("LockKeysSettings",
                        new XElement("AppUsesLightTheme", AppUsesLightTheme),
                        new XElement("ShowCapsLock", ShowCapsLock),
                        new XElement("ShowScrollLock", ShowScrollLock),
                        new XElement("ShowNumLock", ShowNumLock),
                        new XElement("DismissTime", ClampDismissTime(DismissTime)),
                        new XElement("StartAtLogon", StartAtLogon),
                        new XElement("FirstTimeStart", FirstTimeStart)));

                string tempPath = FilePath + ".tmp";
                document.Save(tempPath);

                if (File.Exists(FilePath))
                {
                    File.Delete(FilePath);
                }

                File.Move(tempPath, FilePath);
            }
            catch
            {
                // Settings are a convenience; failing to save shouldn't crash the app.
            }
        }

        public static int ClampDismissTime(int value)
        {
            if (value < 100)
            {
                return 100;
            }

            if (value > 60000)
            {
                return 60000;
            }

            return value;
        }

        private static bool GetBool(XElement root, string name, bool defaultValue)
        {
            XElement element = root.Element(name);
            bool value;

            if (element != null && bool.TryParse(element.Value, out value))
            {
                return value;
            }

            return defaultValue;
        }

        private static int GetInt(XElement root, string name, int defaultValue)
        {
            XElement element = root.Element(name);
            int value;

            if (element != null && int.TryParse(element.Value, out value))
            {
                return value;
            }

            return defaultValue;
        }
    }
}
