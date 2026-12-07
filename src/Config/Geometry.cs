using System;
using System.Collections.Generic;
using AgyBoot.Native;

namespace AgyBoot.Config
{
    public static class BootGeometry
    {
        public static double Clamp(double val, double min = 0.0, double max = 1.0)
        {
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        public static double EaseInOut(double t)
        {
            t = Clamp(t);
            return t * t * (3.0 - 2.0 * t); // Smoothstep S-curve
        }

        public static ScreenFrame InterpolateFrame(List<ScreenFrame> frames, double time)
        {
            if (frames == null || frames.Count == 0)
                return new ScreenFrame(time, 0, 0, 1, 1);

            if (time <= frames[0].Time) return frames[0];
            if (time >= frames[^1].Time) return frames[^1];

            for (int i = 1; i < frames.Count; i++)
            {
                if (time <= frames[i].Time)
                {
                    var a = frames[i - 1];
                    var b = frames[i];
                    double span = b.Time - a.Time;
                    double u = span <= 0.0001 ? 1.0 : Clamp((time - a.Time) / span);
                    return new ScreenFrame(
                        time,
                        a.X + (b.X - a.X) * u,
                        a.Y + (b.Y - a.Y) * u,
                        a.Width + (b.Width - a.Width) * u,
                        a.Height + (b.Height - a.Height) * u
                    );
                }
            }

            return frames[^1];
        }

        public static RECT CalculateDestination(List<ScreenFrame> frames, double time, int windowWidth, int windowHeight, double fadeProgress)
        {
            ScreenFrame frame = InterpolateFrame(frames, time);

            // 原始在视频内的屏幕投影位置
            int rx = (int)Math.Round(frame.X * windowWidth);
            int ry = (int)Math.Round(frame.Y * windowHeight);
            int rw = (int)Math.Round(frame.Width * windowWidth);
            int rh = (int)Math.Round(frame.Height * windowHeight);

            // 全屏最终目标位置
            int fullX = 0;
            int fullY = 0;
            int fullW = windowWidth;
            int fullH = windowHeight;

            double ease = EaseInOut(fadeProgress);

            // 平滑插值从虚拟屏幕插值到全屏真实窗口
            int finalX = (int)Math.Round(rx + (fullX - rx) * ease);
            int finalY = (int)Math.Round(ry + (fullY - ry) * ease);
            int finalW = (int)Math.Round(rw + (fullW - rw) * ease);
            int finalH = (int)Math.Round(rh + (fullH - rh) * ease);

            return new RECT(finalX, finalY, Math.Max(1, finalW), Math.Max(1, finalH));
        }
    }
}
