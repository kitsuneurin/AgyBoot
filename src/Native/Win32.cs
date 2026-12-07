using System;
using System.Runtime.InteropServices;
using System.Text;

namespace AgyBoot.Native
{
    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;

        public int Width => Right - Left;
        public int Height => Bottom - Top;

        public RECT(int left, int top, int width, int height)
        {
            Left = left;
            Top = top;
            Right = left + width;
            Bottom = top + height;
        }

        public override string ToString() => $"RECT(L:{Left}, T:{Top}, W:{Width}, H:{Height})";
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DWM_THUMBNAIL_PROPERTIES
    {
        public uint dwFlags;
        public RECT rcDestination;
        public RECT rcSource;
        public byte opacity;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fVisible;
        [MarshalAs(UnmanagedType.Bool)]
        public bool fSourceClientAreaOnly;
    }

    public static class Win32
    {
        public const uint DWM_TNP_RECTDESTINATION = 0x00000001;
        public const uint DWM_TNP_RECTSOURCE = 0x00000002;
        public const uint DWM_TNP_OPACITY = 0x00000004;
        public const uint DWM_TNP_VISIBLE = 0x00000008;
        public const uint DWM_TNP_SOURCECLIENTAREAONLY = 0x00000010;

        public const int DWMWA_CLOAKED = 14;
        public const int GW_OWNER = 4;
        public const int GWL_EXSTYLE = -20;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int SW_RESTORE = 9;
        public const int SW_SHOW = 5;

        public const uint SWP_NOZORDER = 0x0004;
        public const uint SWP_NOACTIVATE = 0x0010;
        public const uint SWP_FRAMECHANGED = 0x0020;
        public const uint SWP_SHOWWINDOW = 0x0040;
        public const uint SWP_NOOWNERZORDER = 0x0200;

        public const int SM_CXSCREEN = 0;
        public const int SM_CYSCREEN = 1;
        public const int ATTACH_PARENT_PROCESS = -1;

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool AttachConsole(int dwProcessId);

        [DllImport("user32.dll")]
        public static extern int GetSystemMetrics(int nIndex);

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll")]
        public static extern bool SetForegroundWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        public static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        public static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        public static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        public static extern IntPtr GetWindow(IntPtr hWnd, uint uCmd);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

        [DllImport("user32.dll", SetLastError = true, CharSet = CharSet.Auto)]
        public static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        public static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        public static extern IntPtr SendMessageTimeout(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam, uint fuFlags, uint uTimeout, out IntPtr lpdwResult);

        [DllImport("dwmapi.dll")]
        public static extern int DwmRegisterThumbnail(IntPtr hwndDestination, IntPtr hwndSource, out IntPtr phThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUnregisterThumbnail(IntPtr hThumbnailId);

        [DllImport("dwmapi.dll")]
        public static extern int DwmUpdateThumbnailProperties(IntPtr hThumbnailId, ref DWM_THUMBNAIL_PROPERTIES ptnProperties);

        [DllImport("dwmapi.dll")]
        public static extern int DwmGetWindowAttribute(IntPtr hwnd, int dwAttribute, out int pvAttribute, int cbAttribute);

        public static RECT GetClientScreenBounds(IntPtr hWnd)
        {
            if (!GetClientRect(hWnd, out RECT rc)) return default;
            POINT pt = new POINT();
            if (!ClientToScreen(hWnd, ref pt)) return default;
            return new RECT(pt.X, pt.Y, rc.Width, rc.Height);
        }

        public static bool IsResponsive(IntPtr hWnd, uint timeoutMs = 80)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return false;
            return SendMessageTimeout(hWnd, 0, IntPtr.Zero, IntPtr.Zero, 2, timeoutMs, out _) != IntPtr.Zero;
        }

        public static string GetText(IntPtr hWnd)
        {
            var sb = new StringBuilder(512);
            GetWindowText(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static string GetClass(IntPtr hWnd)
        {
            var sb = new StringBuilder(256);
            GetClassName(hWnd, sb, sb.Capacity);
            return sb.ToString();
        }

        public static bool AlignClient(IntPtr hWnd, RECT desiredClient)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd)) return false;

            if (IsIconic(hWnd) || IsZoomed(hWnd))
            {
                ShowWindow(hWnd, SW_RESTORE);
                System.Threading.Thread.Sleep(40);
            }

            for (int attempt = 0; attempt < 3; attempt++)
            {
                if (!GetWindowRect(hWnd, out RECT winRect)) return false;
                RECT curClient = GetClientScreenBounds(hWnd);
                if (curClient.Width <= 0 || curClient.Height <= 0) return false;

                // 计算非客户区外边框差量
                int leftBorder = curClient.Left - winRect.Left;
                int topBorder = curClient.Top - winRect.Top;
                int rightBorder = winRect.Right - curClient.Right;
                int bottomBorder = winRect.Bottom - curClient.Bottom;

                int targetWinX = desiredClient.Left - leftBorder;
                int targetWinY = desiredClient.Top - topBorder;
                int targetWinW = desiredClient.Width + leftBorder + rightBorder;
                int targetWinH = desiredClient.Height + topBorder + bottomBorder;

                SetWindowPos(hWnd, IntPtr.Zero, targetWinX, targetWinY, targetWinW, targetWinH, 
                    SWP_NOZORDER | SWP_NOACTIVATE | SWP_FRAMECHANGED | SWP_SHOWWINDOW);

                RECT actual = GetClientScreenBounds(hWnd);
                if (Math.Abs(actual.Left - desiredClient.Left) <= 3 &&
                    Math.Abs(actual.Top - desiredClient.Top) <= 3 &&
                    Math.Abs(actual.Width - desiredClient.Width) <= 3 &&
                    Math.Abs(actual.Height - desiredClient.Height) <= 3)
                {
                    return true;
                }
            }

            return true;
        }
    }
}
