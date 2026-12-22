using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Validates and repairs stage spawn and revival points against actual walkable terrain masks
    /// so players never revive over bottomless gaps or spawn bunched up on the same side.
    /// </summary>
    public static class StageSpawnSanitizer
    {
        private readonly record struct WalkableSpan(double LeftX, double RightX, double SurfaceY)
        {
            public double Width => RightX - LeftX;
            public double MidX => (LeftX + RightX) * 0.5;
        }

        public static void Sanitize(PortedStageSpec spec)
        {
            if (spec == null)
                return;

            SanitizeLayout(
                spec.SolidTerrainMask,
                spec.SoftPlatformMasks,
                spec.DeathBounds,
                spec.Spawns,
                spec.Respawns);

            if (spec.AetherLayout != null)
            {
                SanitizeLayout(
                    spec.AetherLayout.SolidTerrainMask ?? spec.SolidTerrainMask,
                    spec.AetherLayout.SoftPlatformMasks.Count > 0 ? spec.AetherLayout.SoftPlatformMasks : spec.SoftPlatformMasks,
                    spec.DeathBounds,
                    spec.AetherLayout.Spawns,
                    spec.AetherLayout.Respawns);
            }
        }

        private static void SanitizeLayout(
            PortedMaskImage? solidMask,
            IReadOnlyList<PortedMaskImage> softPlats,
            RectD deathBounds,
            List<PortedSpawnPoint> spawns,
            List<PortedSpawnPoint> respawns)
        {
            var solidSpans = ExtractSpans(solidMask);
            var fallbackSpans = solidSpans.Count > 0 ? solidSpans : ExtractSpans(softPlats);
            if (fallbackSpans.Count == 0)
                return;

            var allSupportSpans = solidSpans.Count > 0
                ? solidSpans.Concat(ExtractSpans(softPlats)).ToList()
                : fallbackSpans;

            SanitizeRespawns(respawns, solidSpans.Count > 0 ? solidSpans : fallbackSpans, allSupportSpans, deathBounds);
            SanitizeSpawns(spawns, solidSpans.Count > 0 ? solidSpans : fallbackSpans, allSupportSpans);
        }

        private static void SanitizeRespawns(
            List<PortedSpawnPoint> respawns,
            IReadOnlyList<WalkableSpan> primarySpans,
            IReadOnlyList<WalkableSpan> allSupportSpans,
            RectD deathBounds)
        {
            var topSurfaceY = primarySpans.Min(s => s.SurfaceY);
            var existingY = respawns.Count > 0 ? respawns.Average(r => r.Y) : topSurfaceY - 95.0;
            var safeRespY = Math.Min(existingY, topSurfaceY - 80.0);
            var minSafeY = deathBounds.Y + 70.0;
            if (safeRespY < minSafeY)
                safeRespY = Math.Min(topSurfaceY - 45.0, minSafeY);

            var allSupported = respawns.Count >= 4
                && respawns.Take(4).All(r => HasSupportBelow(r.X, r.Y, primarySpans, marginPx: 14.0));
            if (allSupported)
            {
                for (var i = 0; i < respawns.Count; i++)
                {
                    if (respawns[i].Y > safeRespY)
                        respawns[i] = respawns[i] with { Y = safeRespY };
                }
                return;
            }

            var major = GetMajorSpans(primarySpans);
            respawns.Clear();
            if (major.Count >= 2)
            {
                var left = major[0];
                var right = major[^1];
                var leftY = Math.Min(safeRespY, left.SurfaceY - 80.0);
                var rightY = Math.Min(safeRespY, right.SurfaceY - 80.0);
                respawns.Add(new PortedSpawnPoint(ClampOnSpan(left.MidX - 18, left, 18), leftY));
                respawns.Add(new PortedSpawnPoint(ClampOnSpan(right.MidX + 18, right, 18), rightY));
                respawns.Add(new PortedSpawnPoint(ClampOnSpan(left.MidX + 18, left, 18), leftY));
                respawns.Add(new PortedSpawnPoint(ClampOnSpan(right.MidX - 18, right, 18), rightY));
                return;
            }

            var main = major[0];
            var mainY = Math.Min(safeRespY, main.SurfaceY - 80.0);
            double[] offsets = { -36, 36, -12, 12 };
            for (var i = 0; i < 4; i++)
            {
                var rx = ClampOnSpan(main.MidX + offsets[i], main, 18);
                respawns.Add(new PortedSpawnPoint(rx, mainY));
            }
        }

        private static void SanitizeSpawns(
            List<PortedSpawnPoint> spawns,
            IReadOnlyList<WalkableSpan> primarySpans,
            IReadOnlyList<WalkableSpan> allSupportSpans)
        {
            var major = GetMajorSpans(primarySpans);
            var minX = primarySpans.Min(s => s.LeftX);
            var maxX = primarySpans.Max(s => s.RightX);
            var totalExtent = maxX - minX;
            var stageMidX = (minX + maxX) * 0.5;

            var needsReposition = spawns.Count < 2;
            if (!needsReposition)
            {
                var p1 = spawns[0];
                var p2 = spawns[1];
                var p1Ok = HasSupportBelow(p1.X, p1.Y, allSupportSpans, marginPx: 10.0);
                var p2Ok = HasSupportBelow(p2.X, p2.Y, allSupportSpans, marginPx: 10.0);
                var dist = Math.Abs(p1.X - p2.X);
                var minRequiredDist = Math.Min(110.0, Math.Max(60.0, totalExtent * 0.25));
                var sameSide = totalExtent >= 220.0
                    && ((p1.X - stageMidX) * (p2.X - stageMidX) > 0)
                    && dist < totalExtent * 0.35;

                if (!p1Ok || !p2Ok || dist < minRequiredDist || sameSide)
                    needsReposition = true;
            }

            if (needsReposition)
            {
                spawns.Clear();
                if (major.Count >= 2)
                {
                    var left = major[0];
                    var right = major[^1];
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(left.MidX, left, 18), left.SurfaceY - 24, FaceLeft: false));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(right.MidX, right, 18), right.SurfaceY - 24, FaceLeft: true));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(left.MidX + Math.Min(36, left.Width * 0.2), left, 18), left.SurfaceY - 24, FaceLeft: false));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(right.MidX - Math.Min(36, right.Width * 0.2), right, 18), right.SurfaceY - 24, FaceLeft: true));
                }
                else
                {
                    var main = major[0];
                    var spread = Math.Min(160.0, Math.Max(36.0, main.Width * 0.30));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(main.MidX - spread, main, 18), main.SurfaceY - 24, FaceLeft: false));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(main.MidX + spread, main, 18), main.SurfaceY - 24, FaceLeft: true));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(main.MidX - spread * 0.45, main, 18), main.SurfaceY - 24, FaceLeft: false));
                    spawns.Add(new PortedSpawnPoint(ClampOnSpan(main.MidX + spread * 0.45, main, 18), main.SurfaceY - 24, FaceLeft: true));
                }
                return;
            }

            // Ensure P3/P4 also have support and facing directions make sense
            for (var i = 0; i < spawns.Count; i++)
            {
                var sp = spawns[i];
                if (!HasSupportBelow(sp.X, sp.Y, allSupportSpans, marginPx: 8.0))
                {
                    var nearest = primarySpans.OrderBy(s => Math.Abs(s.MidX - sp.X)).First();
                    sp = new PortedSpawnPoint(ClampOnSpan(sp.X, nearest, 18), nearest.SurfaceY - 24, sp.FaceLeft);
                }
                if (i == 0 && spawns.Count >= 2)
                    sp = sp with { FaceLeft = sp.X > spawns[1].X };
                else if (i == 1)
                    sp = sp with { FaceLeft = sp.X >= spawns[0].X };
                spawns[i] = sp;
            }
        }

        private static List<WalkableSpan> GetMajorSpans(IReadOnlyList<WalkableSpan> spans)
        {
            var maxW = spans.Max(s => s.Width);
            var major = spans.Where(s => s.Width >= Math.Max(48.0, maxW * 0.25)).OrderBy(s => s.LeftX).ToList();
            if (major.Count == 0)
                major.Add(spans.OrderByDescending(s => s.Width).First());
            return major;
        }

        private static bool HasSupportBelow(double x, double y, IReadOnlyList<WalkableSpan> spans, double marginPx)
        {
            foreach (var s in spans)
            {
                var m = Math.Min(marginPx, s.Width * 0.25);
                if (x >= s.LeftX + m && x <= s.RightX - m && s.SurfaceY >= y - 40.0)
                    return true;
            }
            return false;
        }

        private static double ClampOnSpan(double x, WalkableSpan span, double marginPx)
        {
            var m = Math.Min(marginPx, span.Width * 0.25);
            return Math.Clamp(x, span.LeftX + m, span.RightX - m);
        }

        private static List<WalkableSpan> ExtractSpans(IReadOnlyList<PortedMaskImage> masks)
        {
            var all = new List<WalkableSpan>();
            foreach (var m in masks)
                all.AddRange(ExtractSpans(m));
            return all;
        }

        private static List<WalkableSpan> ExtractSpans(PortedMaskImage? mask)
        {
            var spans = new List<WalkableSpan>();
            if (mask == null || string.IsNullOrWhiteSpace(mask.PngPath) || !File.Exists(mask.PngPath))
                return spans;
            if (Math.Abs(mask.ScaleX) < 1e-6 || Math.Abs(mask.ScaleY) < 1e-6)
                return spans;

            try
            {
                using var bmp = new Bitmap(mask.PngPath);
                var w = bmp.Width;
                var h = bmp.Height;
                var spanStart = -1;
                var minTopRow = int.MaxValue;

                for (var x = 0; x < w; x++)
                {
                    var topRow = -1;
                    for (var y = 0; y < h; y++)
                    {
                        if (bmp.GetPixel(x, y).A > 20)
                        {
                            topRow = y;
                            break;
                        }
                    }

                    if (topRow >= 0)
                    {
                        if (spanStart < 0)
                        {
                            spanStart = x;
                            minTopRow = topRow;
                        }
                        else if (topRow < minTopRow)
                        {
                            minTopRow = topRow;
                        }
                    }
                    else if (spanStart >= 0)
                    {
                        TryAddSpan(spans, mask, spanStart, x - 1, minTopRow);
                        spanStart = -1;
                        minTopRow = int.MaxValue;
                    }
                }

                if (spanStart >= 0)
                    TryAddSpan(spans, mask, spanStart, w - 1, minTopRow);
            }
            catch { }

            return spans;
        }

        private static void TryAddSpan(List<WalkableSpan> spans, PortedMaskImage mask, int startCol, int endCol, int topRow)
        {
            var leftX = mask.X + startCol * mask.ScaleX;
            var rightX = mask.X + (endCol + 1) * mask.ScaleX;
            if (rightX - leftX < 28.0)
                return;
            var surfaceY = mask.Y + topRow * mask.ScaleY;
            spans.Add(new WalkableSpan(leftX, rightX, surfaceY));
        }
    }
}
