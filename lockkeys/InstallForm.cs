using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LockKeys
{
    internal sealed class InstallForm : Form
    {
        private readonly Label infoLabel;
        private readonly Label pathLabel;
        private readonly Label stepsLabel;
        private readonly Button installButton;
        private readonly Button cancelButton;
        private string completedSteps = string.Empty;
        private bool installing;

        public bool InstallCompleted { get; private set; }

        public InstallForm()
        {
            Text = "Install LockKeys";
            ClientSize = new Size(520, 342);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.White;
            Font = new Font("Segoe UI", 9F);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                // Keep the default icon if extraction isn't possible.
            }

            var header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 72;
            header.BackColor = Color.FromArgb(255, 102, 0);
            header.Paint += (sender, e) =>
            {
                using (var brush = new LinearGradientBrush(
                    header.ClientRectangle,
                    Color.FromArgb(255, 102, 0),
                    Color.FromArgb(179, 71, 0),
                    LinearGradientMode.Vertical))
                {
                    e.Graphics.FillRectangle(brush, header.ClientRectangle);
                }
            };

            var titleLabel = new Label();
            titleLabel.AutoSize = true;
            titleLabel.BackColor = Color.Transparent;
            titleLabel.Font = new Font("Segoe UI Semibold", 18F, FontStyle.Bold);
            titleLabel.ForeColor = Color.White;
            titleLabel.Location = new Point(12, 10);
            titleLabel.Text = "Install LockKeys";
            header.Controls.Add(titleLabel);

            var subtitleLabel = new Label();
            subtitleLabel.AutoSize = true;
            subtitleLabel.BackColor = Color.Transparent;
            subtitleLabel.ForeColor = Color.White;
            subtitleLabel.Location = new Point(15, 45);
            subtitleLabel.Text = "LockKeys needs to install itself before it can run.";
            header.Controls.Add(subtitleLabel);

            infoLabel = new Label();
            infoLabel.Location = new Point(18, 88);
            infoLabel.Size = new Size(484, 54);
            infoLabel.Text = "LockKeys will copy itself into your AppData folder and run from there.\r\nAfter installation the original copy will be deleted.";
            Controls.Add(infoLabel);

            pathLabel = new Label();
            pathLabel.AutoEllipsis = true;
            pathLabel.ForeColor = Color.DimGray;
            pathLabel.Location = new Point(18, 148);
            pathLabel.Size = new Size(484, 18);
            pathLabel.Text = "Install location: " + Installer.InstalledExePath;
            Controls.Add(pathLabel);

            stepsLabel = new Label();
            stepsLabel.BackColor = Color.FromArgb(250, 250, 250);
            stepsLabel.BorderStyle = BorderStyle.FixedSingle;
            stepsLabel.Location = new Point(18, 176);
            stepsLabel.Size = new Size(484, 110);
            stepsLabel.Text = "Ready to install.";
            stepsLabel.Padding = new Padding(6);
            Controls.Add(stepsLabel);

            installButton = new Button();
            installButton.Location = new Point(328, 300);
            installButton.Size = new Size(88, 30);
            installButton.Text = "Install";
            installButton.UseVisualStyleBackColor = true;
            installButton.Click += installButton_Click;
            Controls.Add(installButton);

            cancelButton = new Button();
            cancelButton.Location = new Point(422, 300);
            cancelButton.Size = new Size(80, 30);
            cancelButton.Text = "Cancel";
            cancelButton.UseVisualStyleBackColor = true;
            cancelButton.Click += cancelButton_Click;
            Controls.Add(cancelButton);

            AcceptButton = installButton;
            CancelButton = cancelButton;

            Controls.Add(header);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (installing && !InstallCompleted)
            {
                e.Cancel = true;
                return;
            }

            base.OnFormClosing(e);
        }

        private async void installButton_Click(object sender, EventArgs e)
        {
            installing = true;
            InstallCompleted = false;
            completedSteps = string.Empty;
            stepsLabel.Text = string.Empty;
            infoLabel.Text = "Installing LockKeys...";
            installButton.Enabled = false;
            cancelButton.Enabled = false;

            try
            {
                await RunStepAsync("Creating installation folder", Installer.CreateInstallDirectory);
                await RunStepAsync("Copying LockKeys.exe", Installer.CopyExecutableToInstallLocation);
                await RunStepAsync("Configuring startup and uninstall entries", Installer.ConfigureRegistry);

                completedSteps += "\u2713 Installation complete.\r\n";
                stepsLabel.Text = completedSteps;
                infoLabel.Text = "LockKeys has been installed successfully.";
                InstallCompleted = true;
                installing = false;

                await Task.Delay(900);
                Close();
            }
            catch (Exception ex)
            {
                installing = false;
                stepsLabel.Text = completedSteps;
                infoLabel.Text = "Installation failed.";
                MessageBox.Show(
                    this,
                    "LockKeys could not be installed.\r\n\r\n" + ex.Message,
                    "LockKeys Installer",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                installButton.Text = "Retry";
                installButton.Enabled = true;
                cancelButton.Text = "Close";
                cancelButton.Enabled = true;
            }
        }

        private void cancelButton_Click(object sender, EventArgs e)
        {
            Close();
        }

        private async Task RunStepAsync(string description, Action action)
        {
            stepsLabel.Text = completedSteps + "> " + description + "...";
            await Task.Delay(140);
            await Task.Run(action);
            completedSteps += "\u2713 " + description + "\r\n";
            stepsLabel.Text = completedSteps;
            await Task.Delay(60);
        }
    }
}
