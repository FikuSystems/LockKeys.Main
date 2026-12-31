using System;
using System.Runtime.InteropServices;
using System.Text;

namespace LockKeys
{
    /// <summary>
    /// Detects whether the current foreground window is a fullscreen application (games, fullscreen video, etc.).
    /// </summary>
    internal static class FullscreenDetector
    {
        private const uint MonitorDefaultToNearest = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct Rect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MonitorInfo
        {
            public int Size;
            public Rect Monitor;
            public Rect WorkArea;
            public uint Flags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hWnd, uint flags);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MonitorInfo monitorInfo);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        public static bool IsFullscreenForeground()
        {
            IntPtr foreground = GetForegroundWindow();
            if (foreground == IntPtr.Zero || !IsWindowVisible(foreground) || IsIconic(foreground))
            {
                return false;
            }

            var classNameBuilder = new StringBuilder(256);
            GetClassName(foreground, classNameBuilder, classNameBuilder.Capacity);
            string className = classNameBuilder.ToString();

            // The desktop, taskbar, and shell surfaces also cover the monitor but are not fullscreen apps.
            if (className == "Progman" ||
                className == "WorkerW" ||
                className == "Shell_TrayWnd" ||
                className == "Shell_SecondaryTrayWnd")
            {
                return false;
            }

            Rect windowRect;
            if (!GetWindowRect(foreground, out windowRect))
            {
                return false;
            }

            IntPtr monitor = MonitorFromWindow(foreground, MonitorDefaultToNearest);
            if (monitor == IntPtr.Zero)
            {
                return false;
            }

            var monitorInfo = new MonitorInfo();
            monitorInfo.Size = Marshal.SizeOf(typeof(MonitorInfo));
            if (!GetMonitorInfo(monitor, ref monitorInfo))
            {
                return false;
            }

            Rect monitorRect = monitorInfo.Monitor;

            return windowRect.Left <= monitorRect.Left &&
                   windowRect.Top <= monitorRect.Top &&
                   windowRect.Right >= monitorRect.Right &&
                   windowRect.Bottom >= monitorRect.Bottom;
        }
    }
}
