using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace LockKeys
{
    internal static class Installer
    {
        public const string AppName = "LockKeys";
        public const string ExecutableName = "LockKeys.exe";
        private const string UninstallKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\LockKeys";

        public static string AppDataDir
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    AppName);
            }
        }

        public static string InstalledExePath
        {
            get { return Path.Combine(AppDataDir, ExecutableName); }
        }

        public static string CurrentExePath
        {
            get
            {
                string path = Assembly.GetExecutingAssembly().Location;
                if (string.IsNullOrEmpty(path))
                {
                    path = Application.ExecutablePath;
                }
                return path;
            }
        }

        public static bool IsInstalledLocation
        {
            get
            {
                try
                {
                    return string.Equals(
                        Path.GetFullPath(CurrentExePath),
                        Path.GetFullPath(InstalledExePath),
                        StringComparison.OrdinalIgnoreCase);
                }
                catch
                {
                    return false;
                }
            }
        }

        public static void CreateInstallDirectory()
        {
            Directory.CreateDirectory(AppDataDir);
        }

        public static void CopyExecutableToInstallLocation()
        {
            string source = Path.GetFullPath(CurrentExePath);
            string destination = Path.GetFullPath(InstalledExePath);

            if (string.Equals(source, destination, StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            Directory.CreateDirectory(AppDataDir);

            string tempPath = destination + ".new";
            try
            {
                File.Copy(source, tempPath, true);

                if (File.Exists(destination))
                {
                    File.Delete(destination);
                }

                File.Move(tempPath, destination);
            }
            finally
            {
                try
                {
                    if (File.Exists(tempPath))
                    {
                        File.Delete(tempPath);
                    }
                }
                catch
                {
                    // Ignore cleanup failure.
                }
            }
        }

        public static void ConfigureRegistry()
        {
            string destination = InstalledExePath;
            bool startup = AppSettings.Current.StartAtLogon || StartupManager.HasAnyEntry();
            StartupManager.SetEnabled(startup, destination);
            WriteUninstallRegistry(destination);
        }

        public static void Install()
        {
            CreateInstallDirectory();
            CopyExecutableToInstallLocation();
            ConfigureRegistry();
        }

        public static void Uninstall()
        {
            try
            {
                StartupManager.SetEnabled(false, InstalledExePath);
            }
            catch
            {
                // Continue removing the rest even if the startup entry can't be touched.
            }

            try
            {
                Registry.CurrentUser.DeleteSubKeyTree(UninstallKeyPath, false);
            }
            catch
            {
                // Continue uninstalling.
            }

            CloseOtherInstances();
            ScheduleDeleteDirectory(AppDataDir);
        }

        private static void CloseOtherInstances()
        {
            int currentProcessId = Process.GetCurrentProcess().Id;

            try
            {
                foreach (Process process in Process.GetProcessesByName(AppName))
                {
                    if (process.Id == currentProcessId)
                    {
                        continue;
                    }

                    try
                    {
                        process.Kill();
                    }
                    catch
                    {
                        // The process may already be exiting.
                    }
                    finally
                    {
                        process.Dispose();
                    }
                }
            }
            catch
            {
                // Best effort.
            }
        }

        public static void ScheduleDeleteFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                return;
            }

            string safePath = path.Replace("\"", "");
            RunHiddenCommand("/c ping -n 3 127.0.0.1 >nul & del /f /q \"" + safePath + "\"");
        }

        public static void ScheduleDeleteDirectory(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            {
                return;
            }

            string safePath = path.Replace("\"", "");
            RunHiddenCommand("/c ping -n 3 127.0.0.1 >nul & rmdir /s /q \"" + safePath + "\"");
        }

        private static void WriteUninstallRegistry(string executablePath)
        {
            string version = Assembly.GetExecutingAssembly().GetName().Version.ToString();
            int estimatedSize = 1;

            try
            {
                var fileInfo = new FileInfo(executablePath);
                if (fileInfo.Exists)
                {
                    estimatedSize = Math.Max(1, (int)(fileInfo.Length / 1024));
                }
            }
            catch
            {
                // Non-critical metadata.
            }

            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(UninstallKeyPath))
            {
                if (key == null)
                {
                    return;
                }

                key.SetValue("DisplayName", AppName);
                key.SetValue("DisplayVersion", version);
                key.SetValue("Publisher", "FikuSystems");
                key.SetValue("ProductName", AppName);
                key.SetValue("InstallLocation", AppDataDir);
                key.SetValue("DisplayIcon", executablePath + ",0");
                key.SetValue("UninstallString", "\"" + executablePath + "\" --uninstall");
                key.SetValue("EstimatedSize", estimatedSize, RegistryValueKind.DWord);
                key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            }
        }

        private static void RunHiddenCommand(string arguments)
        {
            try
            {
                var startInfo = new ProcessStartInfo("cmd.exe", arguments)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                };
                Process.Start(startInfo);
            }
            catch
            {
                // Best effort cleanup.
            }
        }
    }

    internal static class StartupManager
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "LockKeys";
        private const string LegacyValueName = "LockKeys.exe";

        public static bool IsEnabled(string executablePath)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    string value = key.GetValue(ValueName) as string;
                    if (string.IsNullOrWhiteSpace(value))
                    {
                        return false;
                    }

                    string normalized = value.Trim();
                    if (normalized.Length >= 2 && normalized.StartsWith("\"", StringComparison.Ordinal) && normalized.EndsWith("\"", StringComparison.Ordinal))
                    {
                        normalized = normalized.Substring(1, normalized.Length - 2);
                    }

                    return string.Equals(normalized, executablePath, StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool HasAnyEntry()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    if (key == null)
                    {
                        return false;
                    }

                    return key.GetValue(ValueName) != null || key.GetValue(LegacyValueName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        public static void SetEnabled(bool enabled, string executablePath)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true) ??
                                     Registry.CurrentUser.CreateSubKey(RunKeyPath))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Could not open the Windows startup registry key.");
                }

                key.DeleteValue(LegacyValueName, false);

                if (enabled)
                {
                    key.SetValue(ValueName, "\"" + executablePath + "\"", RegistryValueKind.String);
                }
                else
                {
                    key.DeleteValue(ValueName, false);
                }
            }
        }
    }
}
