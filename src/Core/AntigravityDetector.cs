using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using AgyBoot.Native;

namespace AgyBoot.Core
{
    public static class AntigravityDetector
    {
        public static string ResolveExecutablePath(string configuredPath)
        {
            if (!string.IsNullOrWhiteSpace(configuredPath) && File.Exists(configuredPath))
                return configuredPath;

            // 1. 标准默认安装路径
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string standardPath = Path.Combine(localApp, @"Programs\antigravity\Antigravity.exe");
            if (File.Exists(standardPath)) return standardPath;

            // 2. 从当前正在运行的进程提取路径
            foreach (var p in Process.GetProcessesByName("Antigravity"))
            {
                try
                {
                    if (p.MainModule?.FileName is string exe && File.Exists(exe))
                        return exe;
                }
                catch { }
            }

            // 3. Program Files 探测
            string progFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string p64 = Path.Combine(progFiles, @"Antigravity\Antigravity.exe");
            if (File.Exists(p64)) return p64;

            return standardPath;
        }

        public static Process? LaunchAntigravity(string exePath, string[]? args)
        {
            if (!File.Exists(exePath))
            {
                throw new FileNotFoundException($"找不到 Antigravity 主程序: {exePath}");
            }

            var startInfo = new ProcessStartInfo
            {
                FileName = exePath,
                UseShellExecute = false,
                WorkingDirectory = Environment.CurrentDirectory
            };

            bool hasRemoteDebug = false;
            if (args != null && args.Length > 0)
            {
                foreach (var arg in args)
                {
                    if (arg.Contains("remote-debugging-port")) hasRemoteDebug = true;
                    startInfo.ArgumentList.Add(arg);
                }
            }

            if (!hasRemoteDebug)
            {
                startInfo.ArgumentList.Add("--remote-debugging-port=0");
            }

            return Process.Start(startInfo);
        }

        public static IntPtr FindMainWindow(string[] processNames)
        {
            if (processNames == null || processNames.Length == 0)
                return IntPtr.Zero;

            var pids = new HashSet<uint>();
            foreach (var name in processNames)
            {
                foreach (var p in Process.GetProcessesByName(name))
                {
                    pids.Add((uint)p.Id);
                }
            }

            if (pids.Count == 0) return IntPtr.Zero;

            IntPtr candidate = IntPtr.Zero;

            Win32.EnumWindows((hWnd, _) =>
            {
                if (!Win32.IsWindowVisible(hWnd)) return true;

                Win32.GetWindowThreadProcessId(hWnd, out uint pid);
                if (!pids.Contains(pid)) return true;

                // 排除 Owned 弹窗和工具条
                if (Win32.GetWindow(hWnd, Win32.GW_OWNER) != IntPtr.Zero) return true;
                if ((Win32.GetWindowLong(hWnd, Win32.GWL_EXSTYLE) & Win32.WS_EX_TOOLWINDOW) != 0) return true;

                // 检查 Cloaked 状态 (虚拟桌面或隐藏)
                if (Win32.DwmGetWindowAttribute(hWnd, Win32.DWMWA_CLOAKED, out int cloaked, sizeof(int)) == 0 && cloaked != 0)
                    return true;

                RECT bounds = Win32.GetClientScreenBounds(hWnd);
                if (bounds.Width < 450 || bounds.Height < 300) return true;

                // 检查响应性
                if (!Win32.IsResponsive(hWnd, 60)) return true;

                candidate = hWnd;
                return false; // 找到最前台的主窗口
            }, IntPtr.Zero);

            return candidate;
        }
    }
}
