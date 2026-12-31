using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace LockKeys
{
    /// <summary>
    /// Common popup behavior: never activates, never steals focus, fades out, and skips fullscreen apps.
    /// </summary>
    public abstract class PopupForm : Form
    {
        private const int WsExToolWindow = 0x00000080;
        private const int WsExNoActivate = 0x08000000;
        private const int WmMouseActivate = 0x0021;
        private const int MaNoActivate = 3;
        private const int SwShowNoActivate = 4;
        private const double FadeStep = 5.0 / 255.0;

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        protected abstract Label StatusLabel { get; }
        protected abstract Label IconLabel { get; }
        protected abstract Timer DismissTimer { get; }
        protected abstract Timer FadeTimer { get; }

        private double currentOpacity = 1.0;
        private bool initialized;

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams createParams = base.CreateParams;
                createParams.ExStyle |= WsExToolWindow | WsExNoActivate;
                return createParams;
            }
        }

        protected void InitializePopup()
        {
            if (initialized)
            {
                return;
            }

            initialized = true;

            DismissTimer.Enabled = false;
            DismissTimer.Tick += DismissTimer_Tick;

            FadeTimer.Enabled = false;
            FadeTimer.Interval = 15;
            FadeTimer.Tick += FadeTimer_Tick;
        }

        public void ShowPopup(bool isOn, int dismissMilliseconds)
        {
            if (IsDisposed || !initialized)
            {
                return;
            }

            if (FullscreenDetector.IsFullscreenForeground())
            {
                HidePopupImmediately();
                return;
            }

            DismissTimer.Stop();
            FadeTimer.Stop();

            StatusLabel.Text = isOn ? "On" : "Off";
            IconLabel.Text = isOn ? "\uE10B" : "\uE10A";

            currentOpacity = 1.0;
            Opacity = 1.0;

            DismissTimer.Interval = AppSettings.ClampDismissTime(dismissMilliseconds);
            PositionOnActiveScreen();

            if (!Visible)
            {
                Show();
            }

            // Guarantee the window is shown without being activated.
            ShowWindow(Handle, SwShowNoActivate);
            DismissTimer.Start();
        }

        public void HidePopupImmediately()
        {
            if (IsDisposed)
            {
                return;
            }

            DismissTimer.Stop();
            FadeTimer.Stop();
            currentOpacity = 1.0;
            Opacity = 1.0;

            if (Visible)
            {
                Hide();
            }
        }

        protected override void WndProc(ref Message message)
        {
            if (message.Msg == WmMouseActivate)
            {
                message.Result = (IntPtr)MaNoActivate;
                return;
            }

            base.WndProc(ref message);
        }

        private void PositionOnActiveScreen()
        {
            Screen screen = Screen.PrimaryScreen;
            IntPtr foreground = GetForegroundWindow();

            if (foreground != IntPtr.Zero)
            {
                try
                {
                    screen = Screen.FromHandle(foreground);
                }
                catch
                {
                    screen = Screen.PrimaryScreen;
                }
            }

            Rectangle workingArea = screen.WorkingArea;
            int xPos = workingArea.Left + (workingArea.Width - Width) / 2;
            int yPos = workingArea.Top + 60;
            Location = new Point(xPos, yPos);
        }

        private void DismissTimer_Tick(object sender, EventArgs e)
        {
            DismissTimer.Stop();

            if (FullscreenDetector.IsFullscreenForeground())
            {
                HidePopupImmediately();
                return;
            }

            FadeTimer.Start();
        }

        private void FadeTimer_Tick(object sender, EventArgs e)
        {
            currentOpacity -= FadeStep;

            if (currentOpacity <= 0)
            {
                FadeTimer.Stop();
                DismissTimer.Stop();
                Hide();
                currentOpacity = 1.0;
                Opacity = 1.0;
            }
            else
            {
                Opacity = currentOpacity;
            }
        }
    }
}
