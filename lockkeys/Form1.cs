using LockKeys;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace lockkeys
{
    public partial class Form1 : Form
    {
        private readonly LockKeyCaps lockkeycaps1 = new LockKeyCaps();
        private readonly LockKeyNum lockkeynum1 = new LockKeyNum();
        private readonly LockKeyScroll lockkeyscroll1 = new LockKeyScroll();

        private bool previousCapsLockState;
        private bool previousNumLockState;
        private bool previousScrollLockState;
        private bool lockStatesInitialized;
        private bool appuseslighttheme;
        private bool loading;

        public Form1()
        {
            InitializeComponent();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            loading = true;
            try
            {
                appuseslighttheme = AppSettings.Current.AppUsesLightTheme;
                radioButton2.Checked = appuseslighttheme;
                radioButton1.Checked = !appuseslighttheme;

                checkBox1.Checked = AppSettings.Current.ShowCapsLock;
                checkBox2.Checked = AppSettings.Current.ShowScrollLock;
                checkBox3.Checked = AppSettings.Current.ShowNumLock;

                textBox1.Text = AppSettings.Current.DismissTime.ToString();

                bool startupEnabled;
                try
                {
                    startupEnabled = StartupManager.IsEnabled(Application.ExecutablePath);
                }
                catch
                {
                    startupEnabled = AppSettings.Current.StartAtLogon;
                }

                checkBox4.Checked = startupEnabled;
                if (AppSettings.Current.StartAtLogon != startupEnabled)
                {
                    AppSettings.Current.StartAtLogon = startupEnabled;
                    AppSettings.Current.Save();
                }

                timer1.Interval = 50;
                ApplyTheme();
                gradients();
                UpdateLockStates();

                if (AppSettings.Current.FirstTimeStart)
                {
                    var firsttime = new firstTimeStart();
                    firsttime.Show();
                }
            }
            finally
            {
                loading = false;
            }
        }

        private void gradients()
        {
            panel1.Paint += (sender, e) =>
            {
                using (LinearGradientBrush brush = new LinearGradientBrush(
                    panel1.ClientRectangle,
                    Color.FromArgb(255, 102, 0),
                    Color.FromArgb(179, 71, 0),
                    LinearGradientMode.Vertical))
                {
                    e.Graphics.FillRectangle(brush, panel1.ClientRectangle);
                }
            };
        }

        private void ApplyTheme()
        {
            Color backColor = appuseslighttheme ? SystemColors.Control : Color.FromArgb(20, 20, 20);
            Color foreColor = appuseslighttheme ? Color.Black : Color.White;

            lockkeycaps1.BackColor = backColor;
            lockkeynum1.BackColor = backColor;
            lockkeyscroll1.BackColor = backColor;

            lockkeycaps1.ForeColor = foreColor;
            lockkeynum1.ForeColor = foreColor;
            lockkeyscroll1.ForeColor = foreColor;
        }

        private static string FormatLockLabel(string name, bool state)
        {
            return name + ": " + (state ? "On" : "Off");
        }

        private void UpdateLockStates()
        {
            bool capsLockState = Control.IsKeyLocked(Keys.CapsLock);
            bool numLockState = Control.IsKeyLocked(Keys.NumLock);
            bool scrollLockState = Control.IsKeyLocked(Keys.Scroll);

            if (!lockStatesInitialized)
            {
                lockStatesInitialized = true;
                previousCapsLockState = capsLockState;
                previousNumLockState = numLockState;
                previousScrollLockState = scrollLockState;

                lblCapsLock.Text = FormatLockLabel("Caps Lock", capsLockState);
                lblNumLock.Text = FormatLockLabel("Num Lock", numLockState);
                lblScrollLock.Text = FormatLockLabel("Scroll Lock", scrollLockState);
                return;
            }

            bool fullscreen = FullscreenDetector.IsFullscreenForeground();

            if (fullscreen)
            {
                lockkeycaps1.HidePopupImmediately();
                lockkeynum1.HidePopupImmediately();
                lockkeyscroll1.HidePopupImmediately();
            }

            if (capsLockState != previousCapsLockState)
            {
                previousCapsLockState = capsLockState;
                lblCapsLock.Text = FormatLockLabel("Caps Lock", capsLockState);

                if (!fullscreen && checkBox1.Checked)
                {
                    lockkeycaps1.ShowPopup(capsLockState, AppSettings.Current.DismissTime);
                }
            }

            if (numLockState != previousNumLockState)
            {
                previousNumLockState = numLockState;
                lblNumLock.Text = FormatLockLabel("Num Lock", numLockState);

                if (!fullscreen && checkBox3.Checked)
                {
                    lockkeynum1.ShowPopup(numLockState, AppSettings.Current.DismissTime);
                }
            }

            if (scrollLockState != previousScrollLockState)
            {
                previousScrollLockState = scrollLockState;
                lblScrollLock.Text = FormatLockLabel("Scroll Lock", scrollLockState);

                if (!fullscreen && checkBox2.Checked)
                {
                    lockkeyscroll1.ShowPopup(scrollLockState, AppSettings.Current.DismissTime);
                }
            }
        }

        private void timer1_Tick(object sender, EventArgs e)
        {
            UpdateLockStates();
        }

        private void panel1_Paint(object sender, PaintEventArgs e)
        {
        }

        private void button1_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
            this.ShowInTaskbar = false;
            this.Hide();

            notifyIcon1.ShowBalloonTip(2000, "LockKeys is hidden to tray", "Double click the icon to open LockKeys settings.", ToolTipIcon.Info);
        }

        private void notifyIcon1_MouseDoubleClick(object sender, MouseEventArgs e)
        {
            ShowSettingsWindow();
        }

        private void ShowSettingsWindow()
        {
            this.WindowState = FormWindowState.Normal;
            this.ShowInTaskbar = true;
            this.Show();
            this.Activate();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void TextBox1_KeyPress(object sender, KeyPressEventArgs e)
        {
            // Allow only numeric characters, backspace, and delete
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            int value;
            if (!int.TryParse(textBox1.Text.Trim(), out value) || value < 100 || value > 60000)
            {
                MessageBox.Show(
                    this,
                    "Enter a dismiss time between 100 and 60000 milliseconds.",
                    "LockKeys",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            AppSettings.Current.DismissTime = value;
            AppSettings.Current.Save();
            textBox1.Text = value.ToString();
        }

        private void SetTheme(bool light)
        {
            if (loading || appuseslighttheme == light)
            {
                return;
            }

            appuseslighttheme = light;
            AppSettings.Current.AppUsesLightTheme = light;
            AppSettings.Current.Save();
            ApplyTheme();
        }

        private void radioButton1_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton1.Checked)
            {
                SetTheme(false);
            }
        }

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {
            if (radioButton2.Checked)
            {
                SetTheme(true);
            }
        }

        private void checkBox1_CheckedChanged(object sender, EventArgs e)
        {
            if (loading)
            {
                return;
            }

            AppSettings.Current.ShowCapsLock = checkBox1.Checked;
            AppSettings.Current.Save();
        }

        private void checkBox2_CheckedChanged(object sender, EventArgs e)
        {
            if (loading)
            {
                return;
            }

            AppSettings.Current.ShowScrollLock = checkBox2.Checked;
            AppSettings.Current.Save();
        }

        private void checkBox3_CheckedChanged(object sender, EventArgs e)
        {
            if (loading)
            {
                return;
            }

            AppSettings.Current.ShowNumLock = checkBox3.Checked;
            AppSettings.Current.Save();
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
        }

        private void Form1_HelpButtonClicked(object sender, System.ComponentModel.CancelEventArgs e)
        {
            About about = new About();
            about.Show();
        }

        private void checkBox4_CheckedChanged(object sender, EventArgs e)
        {
            if (loading)
            {
                return;
            }

            bool enable = checkBox4.Checked;

            try
            {
                StartupManager.SetEnabled(enable, Application.ExecutablePath);
                AppSettings.Current.StartAtLogon = enable;
                AppSettings.Current.Save();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "Could not update the startup setting.\r\n\r\n" + ex.Message,
                    "LockKeys",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);

                loading = true;
                checkBox4.Checked = !enable;
                loading = false;
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            Application.Restart();
        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void toolStripMenuItem2_Click(object sender, EventArgs e)
        {
            ShowSettingsWindow();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            notifyIcon1.Visible = false;
            base.OnFormClosing(e);
        }
    }
}
