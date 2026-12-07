using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace AgyBoot.Config
{
    public sealed class ScreenFrame
    {
        public double Time { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double Width { get; set; }
        public double Height { get; set; }

        public ScreenFrame() { }

        public ScreenFrame(double time, double x, double y, double width, double height)
        {
            Time = time;
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }
    }

    public sealed class BootConfig
    {
        public string DisplayName { get; set; } = "Antigravity Hyperboot";
        public string VideoPath { get; set; } = "media/startup.mp4";
        public string TargetAppPath { get; set; } = "";
        public string[] ProcessNames { get; set; } = new[] { "Antigravity" };
        
        public double HoldAt { get; set; } = 7.0;
        public double TransitionStart { get; set; } = 7.5;
        public double TransitionEnd { get; set; } = 9.5;
        public double MaxWaitSeconds { get; set; } = 15.0;
        public double Volume { get; set; } = 0.8;

        public string WindowMode { get; set; } = "Centered"; // "Fullscreen" or "Centered"
        public int PlayerWidth { get; set; } = 2100;
        public int PlayerHeight { get; set; } = 1350;
        public string StretchMode { get; set; } = "UniformToFill"; // "UniformToFill" (裁切填入), "Fill" (拉伸), "Uniform" (留黑边)
        public bool AdaptToAppBounds { get; set; } = true;
        public bool MatchClientToPlayer { get; set; } = false;
        public bool AutoIntegrateShortcuts { get; set; } = false;
        public string HotStartAction { get; set; } = "Full"; // "Full", "FastHandoff", "InstantFocus"

        public List<ScreenFrame> ScreenFrames { get; set; } = new();

        public static BootConfig Load(string path)
        {
            if (!File.Exists(path))
            {
                var def = CreateDefault();
                Save(path, def);
                return def;
            }

            var json = File.ReadAllText(path);
            var opt = new JsonSerializerOptions { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
            var config = JsonSerializer.Deserialize<BootConfig>(json, opt) ?? CreateDefault();
            config.Validate();
            return config;
        }

        public static void Save(string path, BootConfig cfg)
        {
            var opt = new JsonSerializerOptions { WriteIndented = true };
            var json = JsonSerializer.Serialize(cfg, opt);
            File.WriteAllText(path, json);
        }

        public static BootConfig CreateDefault()
        {
            var cfg = new BootConfig
            {
                DisplayName = "Antigravity Hyperboot",
                VideoPath = "media/startup.mp4",
                TargetAppPath = "",
                ProcessNames = new[] { "Antigravity" },
                HoldAt = 7.0,
                TransitionStart = 7.5,
                TransitionEnd = 9.5,
                MaxWaitSeconds = 15.0,
                Volume = 0.8,
                WindowMode = "Centered",
                PlayerWidth = 2100,
                PlayerHeight = 1350,
                StretchMode = "UniformToFill",
                AdaptToAppBounds = true,
                MatchClientToPlayer = false,
                AutoIntegrateShortcuts = false,
                HotStartAction = "Full",
                ScreenFrames = new List<ScreenFrame>
                {
                    // 默认过渡插值：从局部光幕 (0.15, 0.15, 0.7, 0.7) 平滑推进放大到全屏 (0, 0, 1.0, 1.0)
                    new ScreenFrame(7.5, 0.15, 0.15, 0.70, 0.70),
                    new ScreenFrame(9.5, 0.00, 0.00, 1.00, 1.00)
                }
            };
            return cfg;
        }

        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(VideoPath)) throw new ArgumentException("VideoPath 不能为空");
            if (ProcessNames == null || ProcessNames.Length == 0)
                ProcessNames = new[] { "Antigravity" };
            if (PlayerWidth < 400) PlayerWidth = 2100;
            if (PlayerHeight < 300) PlayerHeight = 1350;
            if (HoldAt <= 0) HoldAt = 7.0;
            if (TransitionStart <= HoldAt) TransitionStart = HoldAt + 0.5;
            if (TransitionEnd <= TransitionStart) TransitionEnd = TransitionStart + 1.5;
            if (MaxWaitSeconds <= 0) MaxWaitSeconds = 15.0;
            if (Volume < 0) Volume = 0;
            if (Volume > 1) Volume = 1;
            if (ScreenFrames == null || ScreenFrames.Count < 2)
            {
                ScreenFrames = new List<ScreenFrame>
                {
                    new ScreenFrame(TransitionStart, 0.15, 0.15, 0.70, 0.70),
                    new ScreenFrame(TransitionEnd, 0.00, 0.00, 1.00, 1.00)
                };
            }
            else
            {
                ScreenFrames.Sort((a, b) => a.Time.CompareTo(b.Time));
            }
        }
    }
}
