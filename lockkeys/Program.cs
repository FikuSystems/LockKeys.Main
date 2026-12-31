using LockKeys;
using System;
using System.Diagnostics;
using System.Linq;
using System.Windows.Forms;

namespace lockkeys
{
    internal static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            args = args ?? new string[0];

            if (args.Any(a => string.Equals(a, "--uninstall", StringComparison.OrdinalIgnoreCase)))
            {
                DialogResult result = MessageBox.Show(
                    "Uninstall LockKeys from this computer?\r\n\r\nThis removes LockKeys, its settings, and its startup entry.",
                    "Uninstall LockKeys",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    try
                    {
                        Installer.Uninstall();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(
                            "LockKeys could not be completely uninstalled.\r\n\r\n" + ex.Message,
                            "Uninstall LockKeys",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Error);
                    }
                }

                return;
            }

            // Running under the debugger or with --no-install is handy for development.
            bool skipInstall = Debugger.IsAttached ||
                               args.Any(a => string.Equals(a, "--no-install", StringComparison.OrdinalIgnoreCase));

            if (Installer.IsInstalledLocation || skipInstall)
            {
                Application.Run(new Form1());
                return;
            }

            bool installed;
            using (var installForm = new InstallForm())
            {
                Application.Run(installForm);
                installed = installForm.InstallCompleted;
            }

            if (installed)
            {
                try
                {
                    Installer.ScheduleDeleteFile(Installer.CurrentExePath);
                    Process.Start(new ProcessStartInfo(Installer.InstalledExePath)
                    {
                        WorkingDirectory = Installer.AppDataDir,
                        UseShellExecute = true
                    });
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "LockKeys was installed, but could not be started automatically.\r\n\r\n" +
                        ex.Message +
                        "\r\n\r\nStart it from:\r\n" +
                        Installer.InstalledExePath,
                        "LockKeys",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
        }
    }
}
