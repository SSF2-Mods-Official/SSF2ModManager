using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Normalizes PNG/GIF stage sprites for Flash <c>mxmlc</c> and composites/crops pixel collision masks.
    /// </summary>
    public static class StageImageProcessor
    {
        public const int MaxFlashBitmapDimension = 8000;

        public sealed record NormalizedSprite(
            string PngPath,
            List<string> ExtraStripPngPaths,
            int FrameCount,
            int FrameWidth,
            int FrameHeight,
            int FramesPerChunk,
            int PixelScale = 1);

        public sealed record MaskSource(
            string Path,
            double WorldX,
            double WorldY,
            double OriginX,
            double OriginY,
            double ScaleX,
            double ScaleY,
            bool RemoveBack = false);

        public sealed record CroppedMaskResult(
            string PngPath,
            double WorldX,
            double WorldY,
            int Width,
            int Height);

        public static NormalizedSprite NormalizeSprite(
            string sourcePath,
            string workDir,
            string baseName,
            int requestedFrames = 1,
            int pixelUpscale = 1,
            bool removeBack = false)
        {
            Directory.CreateDirectory(workDir);
            using var rawImg = Image.FromFile(sourcePath);
            Bitmap? keyedBmp = null;
            if (removeBack && !Path.GetExtension(sourcePath).Equals(".gif", StringComparison.OrdinalIgnoreCase))
                keyedBmp = TryKeyOutBottomLeftBackground(rawImg);
            Image img = (Image?)keyedBmp ?? rawImg;
            try
            {

            var isGif = Path.GetExtension(sourcePath).Equals(".gif", StringComparison.OrdinalIgnoreCase);
            if (isGif)
            {
                var dim = new FrameDimension(img.FrameDimensionsList[0]);
                var gifFrames = Math.Max(1, img.GetFrameCount(dim));
                var fw = img.Width;
                var fh = img.Height;
                return SaveSplitOrSingleStrip(
                    workDir,
                    baseName,
                    gifFrames,
                    fw,
                    fh,
                    (g, frameIdx, destX, destY) =>
                    {
                        img.SelectActiveFrame(dim, frameIdx);
                        g.DrawImage(img, destX, destY, fw, fh);
                    });
            }

            var frames = Math.Max(1, requestedFrames);
            if (frames > img.Width)
                frames = 1;
            var frameW = Math.Max(1, img.Width / frames);
            var frameH = img.Height;

            if (pixelUpscale == 2
                && frameW * 2 <= 3840
                && frameH * 2 <= 2048
                && (long)img.Width * img.Height <= 524288)
            {
                using var srcBmp2x = new Bitmap(img);
                using var upBmp = UpscaleNearest2x(srcBmp2x);
                var upFw = frameW * 2;
                var upFh = frameH * 2;
                if (upBmp.Width <= MaxFlashBitmapDimension && upBmp.Height <= MaxFlashBitmapDimension)
                {
                    var outPath2x = Path.Combine(workDir, baseName + ".png");
                    upBmp.Save(outPath2x, ImageFormat.Png);
                    return new NormalizedSprite(outPath2x, new List<string>(), frames, upFw, upFh, frames, PixelScale: 2);
                }
                var split = SaveSplitOrSingleStrip(
                    workDir,
                    baseName,
                    frames,
                    upFw,
                    upFh,
                    (g, frameIdx, destX, destY) =>
                    {
                        var srcRect = new Rectangle(frameIdx * upFw, 0, upFw, upFh);
                        var dstRect = new Rectangle(destX, destY, upFw, upFh);
                        g.DrawImage(upBmp, dstRect, srcRect, GraphicsUnit.Pixel);
                    });
                return split with { PixelScale = 2 };
            }

            if (img.Width <= MaxFlashBitmapDimension && img.Height <= MaxFlashBitmapDimension)
            {
                var outPath = Path.Combine(workDir, baseName + ".png");
                if (keyedBmp == null && Path.GetExtension(sourcePath).Equals(".png", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(sourcePath, outPath, overwrite: true);
                }
                else
                {
                    using var bmp = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        g.CompositingMode = CompositingMode.SourceCopy;
                        g.DrawImage(img, 0, 0, img.Width, img.Height);
                    }
                    bmp.Save(outPath, ImageFormat.Png);
                }
                return new NormalizedSprite(outPath, new List<string>(), frames, frameW, frameH, frames);
            }

            // Split wide sprite strips into chunks <= MaxFlashBitmapDimension so AIR BitmapData never overflows 8191px.
            using var srcBmp = new Bitmap(img);
            return SaveSplitOrSingleStrip(
                workDir,
                baseName,
                frames,
                frameW,
                frameH,
                (g, frameIdx, destX, destY) =>
                {
                    var srcRect = new Rectangle(frameIdx * frameW, 0, frameW, frameH);
                    var dstRect = new Rectangle(destX, destY, frameW, frameH);
                    g.DrawImage(srcBmp, dstRect, srcRect, GraphicsUnit.Pixel);
                });
            }
            finally
            {
                keyedBmp?.Dispose();
            }
        }

        /// <summary>
        /// Implements GameMaker's <c>removeback=1</c> transparency keying: when the bottom-left pixel is opaque,
        /// all pixels matching its RGB color are made transparent. Returns null when the image already has a
        /// transparent bottom-left corner so callers can skip re-encoding.
        /// </summary>
        private static Bitmap? TryKeyOutBottomLeftBackground(Image source)
        {
            if (source.Width <= 0 || source.Height <= 0)
                return null;
            using var probe = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(probe))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(source, 0, 0, source.Width, source.Height);
            }
            var bl = probe.GetPixel(0, probe.Height - 1);
            if (bl.A <= 16)
                return null;

            var result = new Bitmap(probe.Width, probe.Height, PixelFormat.Format32bppArgb);
            var rect = new Rectangle(0, 0, probe.Width, probe.Height);
            var srcBd = probe.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var dstBd = result.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var remainingOpaque = 0;
            try
            {
                var len = Math.Abs(srcBd.Stride) * probe.Height;
                var buf = new byte[len];
                Marshal.Copy(srcBd.Scan0, buf, 0, len);
                var stride = srcBd.Stride;
                byte kr = bl.R, kg = bl.G, kb = bl.B;
                for (var y = 0; y < probe.Height; y++)
                {
                    var row = y * stride;
                    for (var x = 0; x < probe.Width; x++)
                    {
                        var off = row + x * 4;
                        if (buf[off + 3] > 16)
                        {
                            if (buf[off] == kb && buf[off + 1] == kg && buf[off + 2] == kr)
                            {
                                buf[off] = 0;
                                buf[off + 1] = 0;
                                buf[off + 2] = 0;
                                buf[off + 3] = 0;
                            }
                            else
                            {
                                remainingOpaque++;
                            }
                        }
                    }
                }
                if (remainingOpaque > 0)
                    Marshal.Copy(buf, 0, dstBd.Scan0, len);
            }
            finally
            {
                probe.UnlockBits(srcBd);
                result.UnlockBits(dstBd);
            }
            if (remainingOpaque == 0)
            {
                result.Dispose();
                return null;
            }
            return result;
        }

        private static NormalizedSprite SaveSplitOrSingleStrip(
            string workDir,
            string baseName,
            int totalFrames,
            int frameW,
            int frameH,
            Action<Graphics, int, int, int> drawFrame)
        {
            var framesPerChunk = Math.Max(1, MaxFlashBitmapDimension / Math.Max(1, frameW));
            var chunkPaths = new List<string>();
            for (var start = 0; start < totalFrames; start += framesPerChunk)
            {
                var count = Math.Min(framesPerChunk, totalFrames - start);
                var cw = Math.Max(1, count * frameW);
                var ch = Math.Max(1, frameH);
                var path = start == 0
                    ? Path.Combine(workDir, baseName + ".png")
                    : Path.Combine(workDir, $"{baseName}_part{chunkPaths.Count}.png");
                using var chunkBmp = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(chunkBmp))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    for (var i = 0; i < count; i++)
                        drawFrame(g, start + i, i * frameW, 0);
                }
                chunkBmp.Save(path, ImageFormat.Png);
                chunkPaths.Add(path);
            }

            return new NormalizedSprite(
                chunkPaths[0],
                chunkPaths.Count > 1 ? chunkPaths.GetRange(1, chunkPaths.Count - 1) : new List<string>(),
                totalFrames,
                frameW,
                frameH,
                framesPerChunk);
        }

        /// <summary>
        /// Composites one or more masks into a single tight-cropped solid white/transparent PNG in world space.
        /// </summary>
        public static CroppedMaskResult? BuildCompositeMask(
            IReadOnlyList<MaskSource> sources,
            string outPngPath,
            byte alphaThreshold = 16,
            bool fillSolidInterior = false,
            IReadOnlyList<(double WorldX, double WorldY)>? airSeeds = null,
            int minFloorThicknessPx = 0,
            (double MinX, double MinY, double MaxX, double MaxY)? clipBounds = null)
        {
            if (sources == null || sources.Count == 0)
                return null;

            double minX = double.PositiveInfinity, minY = double.PositiveInfinity;
            double maxX = double.NegativeInfinity, maxY = double.NegativeInfinity;
            var loaded = new List<(Bitmap Bmp, MaskSource Src)>();

            try
            {
                foreach (var src in sources)
                {
                    if (string.IsNullOrWhiteSpace(src.Path) || !File.Exists(src.Path))
                        continue;
                    var rawBmp = new Bitmap(src.Path);
                    Bitmap bmp;
                    if (src.RemoveBack)
                    {
                        var keyed = TryKeyOutBottomLeftBackground(rawBmp);
                        if (keyed != null)
                        {
                            rawBmp.Dispose();
                            bmp = keyed;
                        }
                        else
                        {
                            bmp = rawBmp;
                        }
                    }
                    else
                    {
                        bmp = rawBmp;
                    }
                    loaded.Add((bmp, src));
                    var x0 = src.WorldX - src.OriginX * src.ScaleX;
                    var y0 = src.WorldY - src.OriginY * src.ScaleY;
                    var x1 = x0 + bmp.Width * src.ScaleX;
                    var y1 = y0 + bmp.Height * src.ScaleY;
                    minX = Math.Min(minX, Math.Min(x0, x1));
                    minY = Math.Min(minY, Math.Min(y0, y1));
                    maxX = Math.Max(maxX, Math.Max(x0, x1));
                    maxY = Math.Max(maxY, Math.Max(y0, y1));
                }

                if (loaded.Count == 0 || !double.IsFinite(minX))
                    return null;

                if (clipBounds.HasValue)
                {
                    minX = Math.Max(minX, clipBounds.Value.MinX);
                    minY = Math.Max(minY, clipBounds.Value.MinY);
                    maxX = Math.Min(maxX, clipBounds.Value.MaxX);
                    maxY = Math.Min(maxY, clipBounds.Value.MaxY);
                    if (maxX <= minX || maxY <= minY)
                        return null;
                }

                var extraBottom = Math.Max(0, minFloorThicknessPx);
                var ox = (int)Math.Floor(minX);
                var oy = (int)Math.Floor(minY);
                var cw = Math.Clamp((int)Math.Ceiling(maxX) - ox, 1, 4096);
                var ch = Math.Clamp((int)Math.Ceiling(maxY) - oy + extraBottom, 1, 4096);

                using var canvas = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(canvas))
                {
                    g.Clear(Color.Transparent);
                    g.InterpolationMode = InterpolationMode.NearestNeighbor;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    foreach (var (bmp, src) in loaded)
                    {
                        var dx = (float)(src.WorldX - src.OriginX * src.ScaleX - ox);
                        var dy = (float)(src.WorldY - src.OriginY * src.ScaleY - oy);
                        var dw = (float)(bmp.Width * src.ScaleX);
                        var dh = (float)(bmp.Height * src.ScaleY);
                        g.DrawImage(bmp, dx, dy, dw, dh);
                    }
                }

                if (minFloorThicknessPx > 0)
                    ExtrudeThinFloorsDownward(canvas, alphaThreshold, minFloorThicknessPx);

                return CropToOpaqueMask(canvas, ox, oy, outPngPath, alphaThreshold, fillSolidInterior, airSeeds);
            }
            finally
            {
                foreach (var (bmp, _) in loaded)
                    bmp.Dispose();
            }
        }

        /// <summary>
        /// Ensures thin open solid floors (common in Crusade stages without enclosing underside walls)
        /// have at least <paramref name="minThicknessPx"/> of solid pixels downward from each floor top,
        /// preventing fast-falling / helpless / down-smash ECB tunneling without moving the top surface.
        /// </summary>
        private static void ExtrudeThinFloorsDownward(Bitmap canvas, byte alphaThreshold, int minThicknessPx)
        {
            int w = canvas.Width, h = canvas.Height;
            var grid = ReadOpaqueGrid(canvas, alphaThreshold);
            var thickened = (bool[])grid.Clone();
            var anyAdded = false;

            for (var x = 0; x < w; x++)
            {
                for (var y = 0; y < h; y++)
                {
                    if (!grid[y * w + x])
                        continue;
                    // Only extrude from the top edge of a solid vertical run
                    if (y > 0 && grid[(y - 1) * w + x])
                        continue;
                    var endY = Math.Min(h - 1, y + minThicknessPx - 1);
                    for (var ny = y + 1; ny <= endY; ny++)
                    {
                        var idx = ny * w + x;
                        if (!thickened[idx])
                        {
                            thickened[idx] = true;
                            anyAdded = true;
                        }
                    }
                }
            }

            if (!anyAdded)
                return;

            var rect = new Rectangle(0, 0, w, h);
            var bd = canvas.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                var stride = bd.Stride;
                var buf = new byte[stride * h];
                System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                for (var y = 0; y < h; y++)
                {
                    var row = y * stride;
                    for (var x = 0; x < w; x++)
                    {
                        if (thickened[y * w + x] && !grid[y * w + x])
                        {
                            var off = row + x * 4;
                            buf[off] = 255;
                            buf[off + 1] = 255;
                            buf[off + 2] = 255;
                            buf[off + 3] = 255;
                        }
                    }
                }
                System.Runtime.InteropServices.Marshal.Copy(buf, 0, bd.Scan0, buf.Length);
            }
            finally
            {
                canvas.UnlockBits(bd);
            }
        }

        /// <summary>
        /// Splits a platform mask into separate connected-component PNGs so dropping through one
        /// platform in SSF2 does not disable unrelated platforms.
        /// </summary>
        public static List<CroppedMaskResult> BuildSplitComponentMasks(
            IReadOnlyList<MaskSource> sources,
            string workDir,
            string prefix,
            byte alphaThreshold = 16,
            int minThicknessPx = 10)
        {
            var results = new List<CroppedMaskResult>();
            var compositePath = Path.Combine(workDir, prefix + "_all.png");
            var comp = BuildCompositeMask(sources, compositePath, alphaThreshold);
            if (comp == null)
                return results;

            using var bmp = new Bitmap(comp.PngPath);
            int w = bmp.Width, h = bmp.Height;
            var grid = ReadOpaqueGrid(bmp, alphaThreshold);
            var visited = new bool[w * h];
            var queue = new Queue<int>();

            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var idx = y * w + x;
                    if (!grid[idx] || visited[idx])
                        continue;

                    int minX = x, maxX = x, minY = y, maxY = y;
                    var pixels = new List<int>();
                    visited[idx] = true;
                    queue.Enqueue(idx);
                    while (queue.Count > 0)
                    {
                        var cur = queue.Dequeue();
                        pixels.Add(cur);
                        var cx = cur % w;
                        var cy = cur / w;
                        if (cx < minX) minX = cx;
                        if (cx > maxX) maxX = cx;
                        if (cy < minY) minY = cy;
                        if (cy > maxY) maxY = cy;

                        // 4-px neighborhood bridges minor 1-2px anti-aliased gaps in hand-drawn masks
                        for (var dy = -2; dy <= 2; dy++)
                        {
                            var ny = cy + dy;
                            if (ny < 0 || ny >= h) continue;
                            for (var dx = -2; dx <= 2; dx++)
                            {
                                var nx = cx + dx;
                                if (nx < 0 || nx >= w) continue;
                                var nidx = ny * w + nx;
                                if (grid[nidx] && !visited[nidx])
                                {
                                    visited[nidx] = true;
                                    queue.Enqueue(nidx);
                                }
                            }
                        }
                    }

                    var pw = maxX - minX + 1;
                    var ph = maxY - minY + 1;
                    if (pw < 2 || ph < 1)
                        continue;

                    var outPath = Path.Combine(workDir, $"{prefix}_{results.Count}.png");
                    var outH = ph;
                    if (minThicknessPx > 1)
                    {
                        var topY = new int[pw];
                        Array.Fill(topY, -1);
                        foreach (var pIdx in pixels)
                        {
                            var lx = (pIdx % w) - minX;
                            var ly = (pIdx / w) - minY;
                            if (topY[lx] < 0 || ly < topY[lx])
                                topY[lx] = ly;
                        }
                        // Heal 1px horizontal dropouts caused by NearestNeighbor downscaling
                        for (var lx = 1; lx < pw - 1; lx++)
                        {
                            if (topY[lx] < 0 && topY[lx - 1] >= 0 && topY[lx + 1] >= 0)
                                topY[lx] = Math.Min(topY[lx - 1], topY[lx + 1]);
                        }
                        for (var lx = 0; lx < pw; lx++)
                        {
                            if (topY[lx] >= 0)
                                outH = Math.Max(outH, topY[lx] + minThicknessPx);
                        }
                        var thickSet = new HashSet<int>(pixels.Count + pw * minThicknessPx);
                        foreach (var pIdx in pixels)
                        {
                            var lx = (pIdx % w) - minX;
                            var ly = (pIdx / w) - minY;
                            thickSet.Add(ly * pw + lx);
                        }
                        for (var lx = 0; lx < pw; lx++)
                        {
                            if (topY[lx] < 0) continue;
                            var endY = Math.Min(outH - 1, topY[lx] + minThicknessPx - 1);
                            for (var ly = topY[lx]; ly <= endY; ly++)
                                thickSet.Add(ly * pw + lx);
                        }
                        WriteBinaryMaskPng(outPath, pw, outH, new List<int>(thickSet), pw, 0, 0);
                    }
                    else
                    {
                        WriteBinaryMaskPng(outPath, pw, ph, pixels, w, minX, minY);
                    }
                    results.Add(new CroppedMaskResult(outPath, comp.WorldX + minX, comp.WorldY + minY, pw, outH));
                }
            }

            try { File.Delete(compositePath); } catch { }
            return results;
        }

        public static CroppedMaskResult? CropToOpaqueMask(
            Bitmap src,
            double originWorldX,
            double originWorldY,
            string outPngPath,
            byte alphaThreshold = 16,
            bool fillSolidInterior = false,
            IReadOnlyList<(double WorldX, double WorldY)>? airSeeds = null)
        {
            int w = src.Width, h = src.Height;
            var grid = ReadOpaqueGrid(src, alphaThreshold);
            int minX = w, minY = h, maxX = -1, maxY = -1;
            var opaquePixels = new List<int>();
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    var idx = y * w + x;
                    if (!grid[idx])
                        continue;
                    opaquePixels.Add(idx);
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                }
            }

            if (maxX < minX || maxY < minY)
                return null;

            var cw = maxX - minX + 1;
            var ch = maxY - minY + 1;
            var croppedWorldX = originWorldX + minX;
            var croppedWorldY = originWorldY + minY;

            if (fillSolidInterior && cw > 2 && ch > 2)
            {
                var croppedGrid = new bool[cw * ch];
                for (var cy = 0; cy < ch; cy++)
                {
                    var sy = minY + cy;
                    for (var cx = 0; cx < cw; cx++)
                    {
                        if (grid[sy * w + (minX + cx)])
                            croppedGrid[cy * cw + cx] = true;
                    }
                }
                FillSolidInterior(croppedGrid, cw, ch, croppedWorldX, croppedWorldY, airSeeds);
                var filledPixels = new List<int>(cw * ch / 2);
                for (var i = 0; i < croppedGrid.Length; i++)
                {
                    if (croppedGrid[i])
                        filledPixels.Add(i);
                }
                WriteBinaryMaskPng(outPngPath, cw, ch, filledPixels, cw, 0, 0);
            }
            else
            {
                WriteBinaryMaskPng(outPngPath, cw, ch, opaquePixels, w, minX, minY);
            }
            return new CroppedMaskResult(outPngPath, croppedWorldX, croppedWorldY, cw, ch);
        }

        private static void FillSolidInterior(
            bool[] grid,
            int w,
            int h,
            double worldX,
            double worldY,
            IReadOnlyList<(double WorldX, double WorldY)>? airSeeds)
        {
            // 3x3 dilation seals 1-2px NearestNeighbor corner seams between floor and wall masks.
            var barrier = new bool[w * h];
            for (var y = 0; y < h; y++)
            {
                for (var x = 0; x < w; x++)
                {
                    if (!grid[y * w + x]) continue;
                    var y0 = Math.Max(0, y - 1);
                    var y1 = Math.Min(h - 1, y + 1);
                    var x0 = Math.Max(0, x - 1);
                    var x1 = Math.Min(w - 1, x + 1);
                    for (var ny = y0; ny <= y1; ny++)
                    {
                        var row = ny * w;
                        for (var nx = x0; nx <= x1; nx++)
                            barrier[row + nx] = true;
                    }
                }
            }

            var isAir = new bool[w * h];
            var queue = new Queue<int>();
            void TryEnqueue(int px, int py)
            {
                if (px < 0 || px >= w || py < 0 || py >= h) return;
                var idx = py * w + px;
                if (!barrier[idx] && !isAir[idx])
                {
                    isAir[idx] = true;
                    queue.Enqueue(idx);
                }
            }

            // Seed from top, left, and right borders (not bottom, so grounded towers stay sealed at the bottom).
            for (var x = 0; x < w; x++)
                TryEnqueue(x, 0);
            for (var y = 1; y < h; y++)
            {
                TryEnqueue(0, y);
                TryEnqueue(w - 1, y);
            }

            // Seed from fighter spawns / respawns so enclosed arenas (e.g. ceiling + walls + floor) stay air.
            if (airSeeds != null)
            {
                foreach (var (swx, swy) in airSeeds)
                {
                    var sx = (int)Math.Round(swx - worldX);
                    var sy = (int)Math.Round(swy - worldY);
                    if (sx < 0 || sx >= w || sy < 0 || sy >= h)
                        continue;
                    for (var d = 0; d <= 16 && sy - d >= 0; d++)
                    {
                        var idx = (sy - d) * w + sx;
                        if (!barrier[idx])
                        {
                            TryEnqueue(sx, sy - d);
                            break;
                        }
                    }
                }
            }

            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                var cx = cur % w;
                var cy = cur / w;
                if (cx > 0) TryEnqueue(cx - 1, cy);
                if (cx + 1 < w) TryEnqueue(cx + 1, cy);
                if (cy > 0) TryEnqueue(cx, cy - 1);
                if (cy + 1 < h) TryEnqueue(cx, cy + 1);
            }

            for (var i = 0; i < grid.Length; i++)
            {
                if (!isAir[i] && !barrier[i])
                    grid[i] = true;
            }
        }

        private static bool[] ReadOpaqueGrid(Bitmap bmp, byte alphaThreshold)
        {
            int w = bmp.Width, h = bmp.Height;
            var rect = new Rectangle(0, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var grid = new bool[w * h];
            try
            {
                var bytes = new byte[Math.Abs(data.Stride) * h];
                Marshal.Copy(data.Scan0, bytes, 0, bytes.Length);
                for (var y = 0; y < h; y++)
                {
                    var rowOff = y * Math.Abs(data.Stride);
                    for (var x = 0; x < w; x++)
                    {
                        var a = bytes[rowOff + x * 4 + 3];
                        if (a > alphaThreshold)
                            grid[y * w + x] = true;
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return grid;
        }

        private static void WriteBinaryMaskPng(
            string outPath,
            int w,
            int h,
            List<int> srcIndices,
            int srcWidth,
            int offX,
            int offY)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);
            using var outBmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var rect = new Rectangle(0, 0, w, h);
            var data = outBmp.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                var bytes = new byte[Math.Abs(data.Stride) * h];
                var stride = Math.Abs(data.Stride);
                foreach (var idx in srcIndices)
                {
                    var x = (idx % srcWidth) - offX;
                    var y = (idx / srcWidth) - offY;
                    if (x < 0 || x >= w || y < 0 || y >= h) continue;
                    var p = y * stride + x * 4;
                    bytes[p + 0] = 255;
                    bytes[p + 1] = 255;
                    bytes[p + 2] = 255;
                    bytes[p + 3] = 255;
                }
                Marshal.Copy(bytes, 0, data.Scan0, bytes.Length);
            }
            finally
            {
                outBmp.UnlockBits(data);
            }
            outBmp.Save(outPath, ImageFormat.Png);
        }

        public static NormalizedSprite ExtractSingleFrame(
            string sourcePath,
            string workDir,
            string tag,
            int totalFrames,
            int frameIndex)
        {
            Directory.CreateDirectory(workDir);
            using var bmp = new Bitmap(sourcePath);
            var frames = Math.Max(1, totalFrames);
            if (frames > bmp.Width)
                frames = 1;
            var fw = Math.Max(1, bmp.Width / frames);
            var fh = Math.Max(1, bmp.Height);
            var fi = ((frameIndex % frames) + frames) % frames;
            var outPath = Path.Combine(workDir, $"{tag}_f{fi}.png");

            using var frameBmp = new Bitmap(fw, fh, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(frameBmp))
            {
                g.CompositingMode = CompositingMode.SourceCopy;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.DrawImage(bmp, new Rectangle(0, 0, fw, fh), new Rectangle(fi * fw, 0, fw, fh), GraphicsUnit.Pixel);
            }
            frameBmp.Save(outPath, ImageFormat.Png);
            return new NormalizedSprite(outPath, new List<string>(), 1, fw, fh, 1);
        }

        public static void RenderStagePreviewPng(
            PortedStageSpec spec,
            string outputPngPath,
            int outW = 440,
            int outH = 280)
        {
            const int ViewW = 640;
            const int ViewH = 360;

            double camX = 0.0;
            double camY = 0.0;
            if (spec.SmashBallBounds is { } sb)
                camY = Math.Clamp(sb.Y + sb.Height * 0.5, -60.0, 40.0);
            else if (spec.Spawns.Count > 0)
            {
                double sumY = 0;
                foreach (var sp in spec.Spawns)
                    sumY += sp.Y;
                camY = Math.Clamp(sumY / spec.Spawns.Count - 30.0, -60.0, 40.0);
            }

            var bgRgb = spec.BackdropColorRgb ?? 0x10141Cu;
            var bgColor = Color.FromArgb(255, (int)((bgRgb >> 16) & 0xFF), (int)((bgRgb >> 8) & 0xFF), (int)(bgRgb & 0xFF));

            using var viewBmp = new Bitmap(ViewW, ViewH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(viewBmp))
            {
                g.Clear(bgColor);
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;

                void DrawSprite(PortedWorldSprite ws)
                {
                    if (string.IsNullOrWhiteSpace(ws.PngPath) || !File.Exists(ws.PngPath))
                        return;
                    if (Math.Abs(ws.X) > 3000 || Math.Abs(ws.Y) > 3000)
                        return;
                    using var strip = new Bitmap(ws.PngPath);
                    var perChunk = Math.Max(1, ws.FramesPerChunk);
                    var fw = Math.Clamp(ws.FrameWidth > 0 ? ws.FrameWidth : strip.Width, 1, strip.Width);
                    var fh = Math.Clamp(ws.FrameHeight > 0 ? ws.FrameHeight : strip.Height, 1, strip.Height);

                    var chosenFrame = 0;
                    if (ws.FrameCount > 1 && perChunk > 1)
                    {
                        var bestFrame = 0;
                        var bestOpaque = CountOpaquePixels(strip, 0, fw, fh, 16);
                        if (bestOpaque < 8)
                        {
                            for (var fi = 1; fi < perChunk && (fi + 1) * fw <= strip.Width; fi++)
                            {
                                var cnt = CountOpaquePixels(strip, fi * fw, fw, fh, 16);
                                if (cnt >= 16)
                                {
                                    bestFrame = fi;
                                    break;
                                }
                                if (cnt > bestOpaque)
                                {
                                    bestOpaque = cnt;
                                    bestFrame = fi;
                                }
                            }
                            chosenFrame = bestFrame;
                        }
                    }

                    var srcRect = new Rectangle(chosenFrame * fw, 0, fw, fh);
                    var drawW = fw * ws.ScaleX;
                    var drawH = fh * ws.ScaleY;
                    if (Math.Abs(drawW) < 0.5 || Math.Abs(drawH) < 0.5)
                        return;

                    var worldX = ws.X + camX * ws.ParallaxX;
                    var worldY = ws.Y + camY * ws.ParallaxY;
                    var baseDx = ViewW * 0.5 + worldX - camX;
                    var baseDy = ViewH * 0.5 + worldY - camY;

                    ImageAttributes? attrs = null;
                    if (ws.Alpha < 0.999)
                    {
                        var cm = new ColorMatrix { Matrix33 = (float)Math.Clamp(ws.Alpha, 0.0, 1.0) };
                        attrs = new ImageAttributes();
                        attrs.SetColorMatrix(cm, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                    }

                    try
                    {
                        var absW = Math.Abs(drawW);
                        var absH = Math.Abs(drawH);
                        var xPositions = new List<double>();
                        var yPositions = new List<double>();

                        if (ws.TileX && absW >= 1.0)
                        {
                            var startX = ((baseDx % absW) + absW) % absW - absW;
                            for (var px = startX; px < ViewW + absW; px += absW)
                                xPositions.Add(px);
                        }
                        else
                        {
                            xPositions.Add(baseDx);
                        }

                        if (ws.TileY && absH >= 1.0)
                        {
                            var startY = ((baseDy % absH) + absH) % absH - absH;
                            for (var py = startY; py < ViewH + absH; py += absH)
                                yPositions.Add(py);
                        }
                        else
                        {
                            yPositions.Add(baseDy);
                        }

                        foreach (var px in xPositions)
                        {
                            foreach (var py in yPositions)
                            {
                                var rx = drawW < 0 ? px - absW : px;
                                var ry = drawH < 0 ? py - absH : py;
                                if (drawW < 0)
                                {
                                    var state = g.Save();
                                    g.TranslateTransform((float)(rx + absW), (float)ry);
                                    g.ScaleTransform(-1f, 1f);
                                    var destRect = new Rectangle(0, 0, (int)Math.Round(absW), (int)Math.Round(absH));
                                    if (attrs != null)
                                        g.DrawImage(strip, destRect, srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height, GraphicsUnit.Pixel, attrs);
                                    else
                                        g.DrawImage(strip, destRect, srcRect, GraphicsUnit.Pixel);
                                    g.Restore(state);
                                }
                                else
                                {
                                    var destRect = new Rectangle((int)Math.Round(rx), (int)Math.Round(ry), (int)Math.Round(absW), (int)Math.Round(absH));
                                    if (attrs != null)
                                        g.DrawImage(strip, destRect, srcRect.X, srcRect.Y, srcRect.Width, srcRect.Height, GraphicsUnit.Pixel, attrs);
                                    else
                                        g.DrawImage(strip, destRect, srcRect, GraphicsUnit.Pixel);
                                }
                            }
                        }
                    }
                    finally
                    {
                        attrs?.Dispose();
                    }
                }

                foreach (var ws in spec.WorldSprites)
                {
                    if (!ws.Foreground)
                        DrawSprite(ws);
                }
                foreach (var ws in spec.WorldSprites)
                {
                    if (ws.Foreground)
                        DrawSprite(ws);
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(outputPngPath)!);
            using var finalBmp = new Bitmap(outW, outH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(finalBmp))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                var scale = Math.Max((double)outW / ViewW, (double)outH / ViewH);
                var sw = ViewW * scale;
                var sh = ViewH * scale;
                var sx = (outW - sw) * 0.5;
                var sy = (outH - sh) * 0.5;
                g.DrawImage(viewBmp, (float)sx, (float)sy, (float)sw, (float)sh);
            }
            finalBmp.Save(outputPngPath, ImageFormat.Png);
        }

        private static int CountOpaquePixels(Bitmap bmp, int srcX, int fw, int fh, byte alphaThreshold)
        {
            var w = Math.Min(fw, bmp.Width - srcX);
            var h = Math.Min(fh, bmp.Height);
            if (w <= 0 || h <= 0)
                return 0;
            var rect = new Rectangle(srcX, 0, w, h);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var count = 0;
            try
            {
                var stride = Math.Abs(data.Stride);
                var rowBytes = w * 4;
                var rowBuf = new byte[rowBytes];
                for (var y = 0; y < h; y++)
                {
                    var srcPtr = IntPtr.Add(data.Scan0, y * stride);
                    Marshal.Copy(srcPtr, rowBuf, 0, rowBytes);
                    for (var x = 0; x < w; x++)
                    {
                        if (rowBuf[x * 4 + 3] > alphaThreshold)
                            count++;
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return count;
        }

        private static Bitmap UpscaleNearest2x(Bitmap src)
        {
            var w = src.Width;
            var h = src.Height;
            var dst = new Bitmap(w * 2, h * 2, PixelFormat.Format32bppArgb);
            var rectSrc = new Rectangle(0, 0, w, h);
            var rectDst = new Rectangle(0, 0, w * 2, h * 2);
            using var src32 = src.PixelFormat == PixelFormat.Format32bppArgb
                ? null
                : src.Clone(rectSrc, PixelFormat.Format32bppArgb);
            var activeSrc = src32 ?? src;
            var sData = activeSrc.LockBits(rectSrc, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var dData = dst.LockBits(rectDst, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                var sRow = new int[w];
                var dRow = new int[w * 2];
                for (var y = 0; y < h; y++)
                {
                    Marshal.Copy(IntPtr.Add(sData.Scan0, y * sData.Stride), sRow, 0, w);
                    for (var x = 0; x < w; x++)
                    {
                        var px = sRow[x];
                        dRow[x * 2] = px;
                        dRow[x * 2 + 1] = px;
                    }
                    Marshal.Copy(dRow, 0, IntPtr.Add(dData.Scan0, (y * 2) * dData.Stride), w * 2);
                    Marshal.Copy(dRow, 0, IntPtr.Add(dData.Scan0, (y * 2 + 1) * dData.Stride), w * 2);
                }
            }
            finally
            {
                activeSrc.UnlockBits(sData);
                dst.UnlockBits(dData);
            }
            return dst;
        }
    }
}
