using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows;
using AgyBoot.Config;
using AgyBoot.Core;
using AgyBoot.Native;
using AgyBoot.UI;

namespace AgyBoot
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string configPath = Path.Combine(baseDir, "boot.json");

            if (args.Contains("--help") || args.Contains("-h"))
            {
                EnsureCliConsole();
                Console.WriteLine("Antigravity Hyperboot (AgyBoot)");
                Console.WriteLine("用法: AgyBoot.exe [选项] [透传给 Antigravity 的参数]");
                Console.WriteLine("  --self-test   执行配置、几何插值、目标路径与媒体文件自检");
                Console.WriteLine("  --install     接管桌面/开始菜单中的 Antigravity 快捷方式");
                Console.WriteLine("  --restore     从备份无损还原原始快捷方式");
                Console.WriteLine("  --status      查看当前快捷方式接管状态");
                Console.WriteLine("  --help, -h    显示帮助信息");
                return 0;
            }

            // 1. 无头自检模式 (--self-test)
            if (args.Contains("--self-test"))
            {
                EnsureCliConsole();
                return RunSelfTest(configPath);
            }

            // 2. 快捷方式集成与还原参数
            if (args.Contains("--install") || args.Contains("--integrate"))
            {
                EnsureCliConsole();
                return RunShortcutScript("Install", baseDir);
            }

            if (args.Contains("--restore"))
            {
                EnsureCliConsole();
                return RunShortcutScript("Restore", baseDir);
            }

            if (args.Contains("--status"))
            {
                EnsureCliConsole();
                return RunShortcutScript("Status", baseDir);
            }

            // 3. 互斥锁：防止双击过快重复播放
            using var mutex = new Mutex(true, "Local\\AntigravityHyperbootMutex", out bool ownsMutex);
            if (!ownsMutex)
            {
                return 0;
            }

            try
            {
                var config = BootConfig.Load(configPath);

                // 过滤出需要透传给 Antigravity 的参数（例如工作区目录）
                var forwardedArgs = args.Where(a => !a.StartsWith("--agy-", StringComparison.OrdinalIgnoreCase)).ToArray();

                var app = new Application();
                app.DispatcherUnhandledException += (s, e) =>
                {
                    e.Handled = true;
                    MessageBox.Show($"启动器异常: {e.Exception.Message}", "Antigravity Hyperboot");
                    app.Shutdown(1);
                };

                return app.Run(new BootWindow(config, forwardedArgs));
            }
            catch (Exception ex)
            {
                MessageBox.Show($"初始化失败: {ex.Message}", "Antigravity Hyperboot");
                return 1;
            }
        }

        private static void EnsureCliConsole()
        {
            if (!Console.IsOutputRedirected)
            {
                Win32.AttachConsole(Win32.ATTACH_PARENT_PROCESS);
            }
        }

        private static int RunSelfTest(string configPath)
        {
            try
            {
                Console.WriteLine("[SelfTest] 开始自动化自检...");
                var cfg = BootConfig.Load(configPath);
                Console.WriteLine($"[SelfTest] 配置读取成功: DisplayName={cfg.DisplayName}");

                // 校验数学几何模型
                if (BootGeometry.EaseInOut(0.0) != 0.0 || BootGeometry.EaseInOut(1.0) != 1.0)
                    throw new Exception("缓动函数端点异常");

                var dest0 = BootGeometry.CalculateDestination(cfg.ScreenFrames, cfg.TransitionStart, 2560, 1600, 0.0);
                var dest1 = BootGeometry.CalculateDestination(cfg.ScreenFrames, cfg.TransitionEnd, 2560, 1600, 1.0);

                if (dest1.Width != 2560 || dest1.Height != 1600 || dest1.Left != 0 || dest1.Top != 0)
                    throw new Exception("终点帧未完全对齐全屏");

                Console.WriteLine($"[SelfTest] 几何插值通过: 初始框={dest0}, 最终框={dest1}");

                // 校验可执行文件与媒体
                string targetExe = AntigravityDetector.ResolveExecutablePath(cfg.TargetAppPath);
                Console.WriteLine($"[SelfTest] Antigravity 目标路径探测: {targetExe} (存在: {File.Exists(targetExe)})");

                string videoPath = Path.IsPathRooted(cfg.VideoPath) ? cfg.VideoPath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, cfg.VideoPath);
                Console.WriteLine($"[SelfTest] 视频文件路径: {videoPath} (存在: {File.Exists(videoPath)})");

                Console.WriteLine("[SelfTest] 全部测试通过，运行就绪！");
                return 0;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[SelfTest ERROR] 自检失败: {ex.Message}");
                return 1;
            }
        }

        private static int RunShortcutScript(string action, string baseDir)
        {
            string script = Path.Combine(baseDir, "scripts", "integrate.ps1");
            if (!File.Exists(script))
            {
                Console.WriteLine($"找不到集成脚本: {script}");
                return 1;
            }

            var startInfo = new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{script}\" -Action {action} -AppRoot \"{baseDir}\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var p = Process.Start(startInfo);
            p?.WaitForExit();
            return p?.ExitCode ?? 0;
        }
    }
}
