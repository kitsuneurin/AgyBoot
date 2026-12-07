using System;
using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using AgyBoot.Config;
using AgyBoot.Core;
using AgyBoot.Native;

namespace AgyBoot.UI
{
    public partial class BootWindow : Window
    {
        private readonly BootConfig _cfg;
        private readonly string[]? _forwardedArgs;
        private readonly Stopwatch _wall = new();
        private readonly DispatcherTimer _timer;

        private IntPtr _hostHwnd = IntPtr.Zero;
        private IntPtr _targetHwnd = IntPtr.Zero;
        private IntPtr _thumbnail = IntPtr.Zero;
        private IntPtr _stableTarget = IntPtr.Zero;
        private double _stableSince = 0;
        private double _lastProbe = -1;

        private bool _isReady = false;
        private bool _isAlreadyRunning = false;
        private bool _mediaOpened = false;
        private bool _isHolding = false;
        private bool _isClosing = false;
        private bool _startedTransition = false;
        private bool _thumbnailFailed = false;
        private bool _hasSnappedToApp = false;
        private double _holdStartedAt = -1;

        private RECT _initialPhysicalBounds;

        public BootWindow(BootConfig config, string[]? forwardedArgs)
        {
            InitializeComponent();
            _cfg = config;
            _forwardedArgs = forwardedArgs;

            Title = string.IsNullOrWhiteSpace(_cfg.DisplayName) ? "Antigravity Hyperboot" : _cfg.DisplayName;

            // 设置视频拉伸方式 (默认 UniformToFill 裁切填满，左右多余边缘自动裁掉，画面无变形)
            if (string.Equals(_cfg.StretchMode, "Uniform", StringComparison.OrdinalIgnoreCase))
                MediaView.Stretch = Stretch.Uniform;
            else if (string.Equals(_cfg.StretchMode, "Fill", StringComparison.OrdinalIgnoreCase))
                MediaView.Stretch = Stretch.Fill;
            else
                MediaView.Stretch = Stretch.UniformToFill;

            // 优先尝试读取上次保存的 Antigravity 窗口尺寸
            bool hasCached = TryLoadCachedBounds(out RECT cached);

            if (hasCached && cached.Width >= 400 && cached.Height >= 300)
            {
                _initialPhysicalBounds = cached;
            }
            else
            {
                int screenWidth = Win32.GetSystemMetrics(Win32.SM_CXSCREEN);
                int screenHeight = Win32.GetSystemMetrics(Win32.SM_CYSCREEN);

                if (string.Equals(_cfg.WindowMode, "Fullscreen", StringComparison.OrdinalIgnoreCase))
                {
                    _initialPhysicalBounds = new RECT(0, 0, screenWidth, screenHeight);
                }
                else
                {
                    int w = Math.Min(screenWidth, _cfg.PlayerWidth);
                    int h = Math.Min(screenHeight, _cfg.PlayerHeight);
                    int left = (screenWidth - w) / 2;
                    int top = (screenHeight - h) / 2;
                    _initialPhysicalBounds = new RECT(left, top, w, h);
                }
            }

            WindowStartupLocation = WindowStartupLocation.Manual;

            _timer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(16) // ~60 FPS
            };
            _timer.Tick += OnTick;

            Loaded += OnLoaded;
            SourceInitialized += OnSourceInitialized;
            PreviewKeyDown += OnPreviewKeyDown;

            MouseLeftButtonDown += (s, e) =>
            {
                if (e.ButtonState == MouseButtonState.Pressed && !string.Equals(_cfg.WindowMode, "Fullscreen", StringComparison.OrdinalIgnoreCase))
                {
                    try { DragMove(); } catch { }
                    RECT cur = Win32.GetClientScreenBounds(_hostHwnd);
                    if (cur.Width > 0 && cur.Height > 0) _initialPhysicalBounds = cur;
                }
            };

            MediaView.MediaOpened += (s, e) =>
            {
                _mediaOpened = true;
                if (_isAlreadyRunning && string.Equals(_cfg.HotStartAction, "FastHandoff", StringComparison.OrdinalIgnoreCase))
                {
                    MediaView.Position = TimeSpan.FromSeconds(_cfg.TransitionStart);
                }
                Win32.SetForegroundWindow(_hostHwnd);
            };

            MediaView.MediaFailed += (s, e) =>
            {
                StatusLabel.Text = "启动视频解码异常，直接转入 Antigravity...";
                StatusContainer.Visibility = Visibility.Visible;
                HandOff();
            };

            MediaView.MediaEnded += (s, e) =>
            {
                HandOff();
            };

            Closed += (s, e) =>
            {
                _timer.Stop();
                MediaView.Stop();
                DropThumbnail();
            };
        }

        private void OnSourceInitialized(object? sender, EventArgs e)
        {
            _hostHwnd = new WindowInteropHelper(this).Handle;
            ApplyPhysicalBounds(_initialPhysicalBounds);
        }

        private void ApplyPhysicalBounds(RECT r)
        {
            if (_hostHwnd == IntPtr.Zero) return;
            var dpi = VisualTreeHelper.GetDpi(this);
            Left = r.Left / dpi.DpiScaleX;
            Top = r.Top / dpi.DpiScaleY;
            Width = r.Width / dpi.DpiScaleX;
            Height = r.Height / dpi.DpiScaleY;

            Win32.SetWindowPos(_hostHwnd, new IntPtr(-1), r.Left, r.Top, r.Width, r.Height, Win32.SWP_NOACTIVATE | Win32.SWP_SHOWWINDOW);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _wall.Start();

            // 检查 Antigravity 是否已经运行 (热启动检查)
            _targetHwnd = AntigravityDetector.FindMainWindow(_cfg.ProcessNames);
            _isAlreadyRunning = _targetHwnd != IntPtr.Zero;

            if (!_isAlreadyRunning)
            {
                try
                {
                    string targetExe = AntigravityDetector.ResolveExecutablePath(_cfg.TargetAppPath);
                    AntigravityDetector.LaunchAntigravity(targetExe, _forwardedArgs);
                }
                catch (Exception ex)
                {
                    StatusLabel.Text = $"拉起 Antigravity 失败: {ex.Message} [按 Esc 退出]";
                    StatusContainer.Visibility = Visibility.Visible;
                }
            }
            else
            {
                // 热启动策略
                if (string.Equals(_cfg.HotStartAction, "InstantFocus", StringComparison.OrdinalIgnoreCase))
                {
                    HandOff();
                    return;
                }
            }

            // 加载视频
            string videoFullPath = Path.IsPathRooted(_cfg.VideoPath) ? _cfg.VideoPath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, _cfg.VideoPath);
            if (File.Exists(videoFullPath))
            {
                MediaView.Source = new Uri(videoFullPath);
                MediaView.Volume = BootGeometry.Clamp(_cfg.Volume);
                MediaView.Play();
            }
            else
            {
                StatusLabel.Text = $"未找到启动视频: {_cfg.VideoPath}，正在进入 Antigravity...";
                StatusContainer.Visibility = Visibility.Visible;
                HandOff();
                return;
            }

            _timer.Start();
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape || e.Key == Key.Space || e.Key == Key.Enter)
            {
                e.Handled = true;
                HandOff();
            }
            else if (e.Key == Key.M)
            {
                e.Handled = true;
                ToggleMute();
            }
        }

        private void ToggleMute()
        {
            MediaView.IsMuted = !MediaView.IsMuted;
            MuteBtn.Content = MediaView.IsMuted ? "🔇 M" : "🔊 M";
            MuteBtn.Opacity = 1.0;
        }

        private void MuteBtn_Click(object sender, RoutedEventArgs e)
        {
            ToggleMute();
        }

        private void MuteBtn_MouseEnter(object sender, MouseEventArgs e)
        {
            MuteBtn.Opacity = 1.0;
        }

        private void MuteBtn_MouseLeave(object sender, MouseEventArgs e)
        {
            MuteBtn.Opacity = MediaView.IsMuted ? 0.9 : 0.45;
        }

        private void SkipBtn_Click(object sender, RoutedEventArgs e)
        {
            HandOff();
        }

        private void SkipBtn_MouseEnter(object sender, MouseEventArgs e)
        {
            SkipBtn.Opacity = 1.0;
        }

        private void SkipBtn_MouseLeave(object sender, MouseEventArgs e)
        {
            SkipBtn.Opacity = 0.45;
        }

        private void ProbeTargetWindow()
        {
            double now = _wall.Elapsed.TotalSeconds;
            if (now - _lastProbe < 0.2) return;
            _lastProbe = now;

            IntPtr candidate = AntigravityDetector.FindMainWindow(_cfg.ProcessNames);
            if (candidate == IntPtr.Zero || !Win32.IsResponsive(candidate, 60))
            {
                _isReady = false;
                _stableTarget = IntPtr.Zero;
                return;
            }

            if (Win32.IsIconic(candidate))
            {
                Win32.ShowWindow(candidate, Win32.SW_RESTORE);
                Win32.SetForegroundWindow(_hostHwnd);
            }

            if (candidate != _stableTarget)
            {
                _stableTarget = candidate;
                _stableSince = now;
                _isReady = false;
            }
            else
            {
                // 窗口稳定响应超过 0.4s，认为渲染就绪
                _isReady = (now - _stableSince) >= 0.4;
            }

            _targetHwnd = candidate;

            // 自适应吸附 Antigravity 窗口尺寸 (带防抖保护)
            if (_targetHwnd != IntPtr.Zero && _cfg.AdaptToAppBounds)
            {
                RECT curAgy = Win32.GetClientScreenBounds(_targetHwnd);
                if (curAgy.Width >= 400 && curAgy.Height >= 300)
                {
                    bool needsSnap = !_hasSnappedToApp ||
                                     Math.Abs(_initialPhysicalBounds.Left - curAgy.Left) > 5 ||
                                     Math.Abs(_initialPhysicalBounds.Top - curAgy.Top) > 5 ||
                                     Math.Abs(_initialPhysicalBounds.Width - curAgy.Width) > 5 ||
                                     Math.Abs(_initialPhysicalBounds.Height - curAgy.Height) > 5;

                    if (needsSnap)
                    {
                        _hasSnappedToApp = true;
                        _initialPhysicalBounds = curAgy;
                        ApplyPhysicalBounds(curAgy);
                        SaveCachedBounds(curAgy);
                    }
                }
            }
        }

        private void AlignTargetToPlayer()
        {
            if (!_cfg.MatchClientToPlayer || _targetHwnd == IntPtr.Zero) return;
            RECT hostBounds = Win32.GetClientScreenBounds(_hostHwnd);
            if (hostBounds.Width <= 0 || hostBounds.Height <= 0) hostBounds = _initialPhysicalBounds;
            Win32.AlignClient(_targetHwnd, hostBounds);
            Win32.SetForegroundWindow(_hostHwnd);
        }

        private void RegisterThumbnail()
        {
            if (_thumbnail != IntPtr.Zero || _thumbnailFailed || _targetHwnd == IntPtr.Zero) return;

            int hr = Win32.DwmRegisterThumbnail(_hostHwnd, _targetHwnd, out _thumbnail);
            if (hr != 0)
            {
                _thumbnail = IntPtr.Zero;
                _thumbnailFailed = true;
            }
        }

        private void DropThumbnail()
        {
            if (_thumbnail != IntPtr.Zero)
            {
                try { Win32.DwmUnregisterThumbnail(_thumbnail); } catch { }
                _thumbnail = IntPtr.Zero;
            }
        }

        private void OnTick(object? sender, EventArgs e)
        {
            if (_isClosing) return;

            ProbeTargetWindow();

            double elapsed = _wall.Elapsed.TotalSeconds;
            if (elapsed > Math.Max(_cfg.MaxWaitSeconds + 5.0, _cfg.TransitionEnd + 3.0))
            {
                HandOff();
                return;
            }

            if (!_mediaOpened)
            {
                if (elapsed > 10.0) HandOff();
                return;
            }

            double t = MediaView.Position.TotalSeconds;

            // 1. 挂起检查：若未就绪且到达 HoldAt
            if (!_isReady && !_startedTransition && t >= _cfg.HoldAt)
            {
                if (!_isHolding)
                {
                    MediaView.Pause();
                    MediaView.Position = TimeSpan.FromSeconds(_cfg.HoldAt);
                    _isHolding = true;
                    _holdStartedAt = elapsed;
                }
                else if (_holdStartedAt >= 0 && (elapsed - _holdStartedAt) >= _cfg.MaxWaitSeconds)
                {
                    HandOff();
                    return;
                }
                StatusContainer.Visibility = Visibility.Visible;
                return;
            }

            // 2. 就绪恢复播放
            if (_isHolding && _isReady)
            {
                _isHolding = false;
                StatusContainer.Visibility = Visibility.Collapsed;
                MediaView.Play();
            }

            // 3. 对齐处理
            if (_isReady && t >= _cfg.HoldAt && _cfg.MatchClientToPlayer)
            {
                AlignTargetToPlayer();
            }

            // 4. DWM 实时交接阶段
            if (t >= _cfg.TransitionStart && _isReady)
            {
                _startedTransition = true;
                RegisterThumbnail();

                double progress = BootGeometry.Clamp((t - _cfg.TransitionStart) / (_cfg.TransitionEnd - _cfg.TransitionStart));
                var dpi = VisualTreeHelper.GetDpi(this);
                int winWidth = (int)(ActualWidth * dpi.DpiScaleX);
                int winHeight = (int)(ActualHeight * dpi.DpiScaleY);

                if (_thumbnail != IntPtr.Zero)
                {
                    RECT dest = BootGeometry.CalculateDestination(_cfg.ScreenFrames, t, winWidth, winHeight, progress);

                    var props = new DWM_THUMBNAIL_PROPERTIES
                    {
                        dwFlags = Win32.DWM_TNP_RECTDESTINATION | Win32.DWM_TNP_OPACITY | Win32.DWM_TNP_VISIBLE | Win32.DWM_TNP_SOURCECLIENTAREAONLY,
                        rcDestination = dest,
                        opacity = (byte)Math.Round(255 * progress),
                        fVisible = true,
                        fSourceClientAreaOnly = true
                    };

                    int hr = Win32.DwmUpdateThumbnailProperties(_thumbnail, ref props);
                    if (hr != 0)
                    {
                        DropThumbnail();
                        _thumbnailFailed = true;
                    }
                }

                // DWM 降级回退：淡出播放器
                if (_thumbnailFailed)
                {
                    Opacity = 1.0 - progress;
                }

                if (t >= _cfg.TransitionEnd)
                {
                    HandOff();
                }
            }
        }

        private void HandOff()
        {
            if (_isClosing) return;
            _isClosing = true;

            _timer.Stop();
            DropThumbnail();

            IntPtr app = AntigravityDetector.FindMainWindow(_cfg.ProcessNames);
            if (app != IntPtr.Zero)
            {
                if (Win32.IsIconic(app))
                {
                    Win32.ShowWindow(app, Win32.SW_RESTORE);
                    System.Threading.Thread.Sleep(30);
                }

                if (_cfg.MatchClientToPlayer)
                {
                    RECT hostBounds = Win32.GetClientScreenBounds(_hostHwnd);
                    if (hostBounds.Width <= 0 || hostBounds.Height <= 0) hostBounds = _initialPhysicalBounds;
                    Win32.AlignClient(app, hostBounds);
                }

                Win32.SetForegroundWindow(app);
            }

            Close();
            Application.Current.Shutdown();
        }

        private static string GetCachePath()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ".integration");
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            return Path.Combine(dir, "last-window.json");
        }

        private static bool TryLoadCachedBounds(out RECT bounds)
        {
            bounds = default;
            try
            {
                string path = GetCachePath();
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path);
                    var r = JsonSerializer.Deserialize<RECT>(json);
                    if (r.Width >= 400 && r.Height >= 300)
                    {
                        bounds = r;
                        return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private static void SaveCachedBounds(RECT bounds)
        {
            try
            {
                string path = GetCachePath();
                string json = JsonSerializer.Serialize(bounds);
                File.WriteAllText(path, json);
            }
            catch { }
        }
    }
}
