using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Donor <c>select.png</c> chrome + PA bitmap + name text → pack <c>assets/select.png</c>.
    /// Output is stock SWF select size (74×62) so CSS does not non-uniformly stretch a 44×44 square.
    /// </summary>
    public static class CssSelectChipPng
    {
        /// <summary>Stock select bitmap size (Buu donor bits 12).</summary>
        public const int ChipWidth = 74;
        public const int ChipHeight = 62;
        public const int NameBarHeight = 18; // ~13/44 of 62
        public const string SelectSrcFileName = "select_src.png";
        public const string SelectFileName = "select.png";
        public const string NameFileName = "name.txt";
        public const string DonorSelectRelative = "data/ssf2mm/expansions/select.png";

        public static string WriteSelectChip(string assetsDir, string? displayName = null, IProgress<string>? progress = null)
        {
            if (string.IsNullOrWhiteSpace(assetsDir))
                throw new ArgumentException("assetsDir required.", nameof(assetsDir));
            Directory.CreateDirectory(assetsDir);

            var label = ResolveLabel(assetsDir, displayName);
            var srcPath = Path.Combine(assetsDir, SelectSrcFileName);
            if (!File.Exists(srcPath))
            {
                var legacy = Path.Combine(assetsDir, SelectFileName);
                if (File.Exists(legacy) && !LooksLikeFinalChip(legacy))
                    File.Copy(legacy, srcPath, overwrite: false);
            }

            var basePath = ResolveDonorSelectBase(assetsDir);
            if (basePath == null || !File.Exists(basePath))
                throw new FileNotFoundException(
                    "Donor select chrome missing (data/ssf2mm/expansions/select.png).", basePath ?? DonorSelectRelative);

            using var donor = new Bitmap(basePath);
            // Nearest-neighbor upscale chrome to stock 74×62 (keeps plate color; avoids CSS stretch mush).
            using var chrome = new Bitmap(ChipWidth, ChipHeight, PixelFormat.Format32bppArgb);
            using (var cg = Graphics.FromImage(chrome))
            {
                cg.Clear(Color.Transparent);
                cg.SmoothingMode = SmoothingMode.None;
                cg.InterpolationMode = InterpolationMode.NearestNeighbor;
                cg.PixelOffsetMode = PixelOffsetMode.Half;
                cg.DrawImage(donor, new Rectangle(0, 0, ChipWidth, ChipHeight),
                    new Rectangle(0, 0, donor.Width, donor.Height), GraphicsUnit.Pixel);
            }

            var barH = (int)Math.Round(DetectNameBarHeight(donor) * (ChipHeight / (double)donor.Height));
            barH = Math.Clamp(barH, 12, ChipHeight / 2);

            using var chip = new Bitmap(ChipWidth, ChipHeight, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(chip))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.None;
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                g.DrawImageUnscaled(chrome, 0, 0);

                // PA into plate only.
                var plateRect = new Rectangle(2, barH + 1, ChipWidth - 4, ChipHeight - barH - 3);
                if (File.Exists(srcPath))
                {
                    using var src = Image.FromFile(srcPath);
                    DrawContain(g, src, plateRect);
                }

                // Restore name bar chrome over any PA bleed, then text.
                using (var barSrc = chrome.Clone(new Rectangle(0, 0, ChipWidth, barH), PixelFormat.Format32bppArgb))
                    g.DrawImageUnscaled(barSrc, 0, 0);

                DrawNameCrisp(chip, label, new Rectangle(2, 1, ChipWidth - 4, barH - 2));
            }

            var outPath = Path.Combine(assetsDir, SelectFileName);
            chip.Save(outPath, ImageFormat.Png);
            progress?.Report(
                "Assets: select chip PNG " + ChipWidth + "×" + ChipHeight
                + " (donor→stock) label=\"" + label + "\".");
            return label;
        }

        public static string ResolveLabel(string assetsDir, string? displayName = null)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
                return MenuSlotService.BuildSingleLineChipLabel(displayName.Trim());
            // Prefer pack info.json name / displayName over legacy assets/name.txt.
            try
            {
                var pack = Directory.GetParent(assetsDir)?.FullName;
                if (!string.IsNullOrWhiteSpace(pack))
                {
                    var infoPath = Path.Combine(pack, "info.json");
                    if (File.Exists(infoPath))
                    {
                        var info = Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(infoPath, Encoding.UTF8));
                        var fromInfo = info["name"]?.ToString()?.Trim();
                        if (string.IsNullOrEmpty(fromInfo))
                            fromInfo = info["displayName"]?.ToString()?.Trim(); // legacy only
                        if (!string.IsNullOrEmpty(fromInfo))
                            return MenuSlotService.BuildSingleLineChipLabel(fromInfo);
                    }
                }
            }
            catch { /* fall through */ }
            var namePath = Path.Combine(assetsDir, NameFileName);
            if (File.Exists(namePath))
            {
                var t = File.ReadAllText(namePath, Encoding.UTF8).Trim();
                if (!string.IsNullOrEmpty(t))
                    return MenuSlotService.BuildSingleLineChipLabel(t);
            }
            return "???";
        }

        public static string? ResolveDonorSelectBase(string assetsDir)
        {
            try
            {
                var build = ShellWorkspaceService.FindBuildFolder();
                if (!string.IsNullOrWhiteSpace(build))
                {
                    var fromBuild = Path.Combine(build, DonorSelectRelative.Replace('/', Path.DirectorySeparatorChar));
                    if (File.Exists(fromBuild)) return fromBuild;
                }

                // Legacy: old character/_ui_tpl_donor until Build is refreshed.
                var characterFolder = Directory.GetParent(assetsDir)?.FullName;
                var characterRoot = characterFolder != null
                    ? Directory.GetParent(characterFolder)?.FullName
                    : null;
                if (characterRoot != null)
                {
                    var beside = Path.Combine(characterRoot, "_ui_tpl_donor", "select.png");
                    if (File.Exists(beside)) return beside;
                }
            }
            catch { /* ignore */ }
            return null;
        }

        private static int DetectNameBarHeight(Bitmap donor)
        {
            for (var y = 0; y < donor.Height; y++)
            {
                var c = donor.GetPixel(donor.Width / 2, y);
                if (c.B > 140 && c.G > 100 && c.R < 180 && c.B >= c.R + 20)
                    return Math.Max(8, y);
            }
            return 13;
        }

        private static bool LooksLikeFinalChip(string path)
        {
            try
            {
                using var bmp = new Bitmap(path);
                return bmp.Width == ChipWidth && bmp.Height == ChipHeight;
            }
            catch { return false; }
        }

        private static void DrawContain(Graphics g, Image src, Rectangle dest)
        {
            if (src.Width < 1 || src.Height < 1 || dest.Width < 1 || dest.Height < 1)
                return;
            var scale = Math.Min(dest.Width / (double)src.Width, dest.Height / (double)src.Height);
            var dw = Math.Max(1, (int)Math.Round(src.Width * scale));
            var dh = Math.Max(1, (int)Math.Round(src.Height * scale));
            var dx = dest.X + (dest.Width - dw) / 2;
            var dy = dest.Y + (dest.Height - dh) / 2;
            g.DrawImage(src, new Rectangle(dx, dy, dw, dh));
        }

        /// <summary>
        /// Prefer shrinking font until it fits; only then nearest-neighbor X-fit.
        /// Stamp binary white — no gray AA.
        /// </summary>
        private static void DrawNameCrisp(Bitmap chip, string label, Rectangle bar)
        {
            if (string.IsNullOrEmpty(label) || bar.Width < 2 || bar.Height < 2)
                return;

            using var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            Font? font = null;
            SizeF measured = SizeF.Empty;
            try
            {
                for (var px = Math.Max(8, bar.Height - 1); px >= 6; px--)
                {
                    font?.Dispose();
                    font = new Font("Arial Black", px, FontStyle.Bold, GraphicsUnit.Pixel);
                    using var probe = Graphics.FromImage(chip);
                    probe.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                    measured = probe.MeasureString(label, font, int.MaxValue, sf);
                    if (measured.Width <= bar.Width + 0.5f)
                        break;
                }
                font ??= new Font("Arial Black", 6, FontStyle.Bold, GraphicsUnit.Pixel);

                var srcW = Math.Max(1, (int)Math.Ceiling(measured.Width) + 1);
                var srcH = Math.Max(1, (int)Math.Ceiling(measured.Height) + 1);
                using var glyph = new Bitmap(srcW, srcH, PixelFormat.Format32bppArgb);
                using (var gg = Graphics.FromImage(glyph))
                {
                    gg.Clear(Color.Transparent);
                    gg.SmoothingMode = SmoothingMode.None;
                    gg.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                    using var brush = new SolidBrush(Color.White);
                    gg.DrawString(label, font, brush, 0, 0, sf);
                }
                HardenWhiteMask(glyph);

                Bitmap stamp = glyph;
                Bitmap? fitted = null;
                if (glyph.Width > bar.Width)
                {
                    fitted = new Bitmap(bar.Width, Math.Min(bar.Height, glyph.Height), PixelFormat.Format32bppArgb);
                    using var fg = Graphics.FromImage(fitted);
                    fg.Clear(Color.Transparent);
                    fg.InterpolationMode = InterpolationMode.NearestNeighbor;
                    fg.PixelOffsetMode = PixelOffsetMode.Half;
                    fg.DrawImage(glyph, new Rectangle(0, 0, fitted.Width, fitted.Height),
                        new Rectangle(0, 0, glyph.Width, glyph.Height), GraphicsUnit.Pixel);
                    HardenWhiteMask(fitted);
                    stamp = fitted;
                }

                var ox = bar.X + Math.Max(0, (bar.Width - stamp.Width) / 2);
                var oy = bar.Y + Math.Max(0, (bar.Height - stamp.Height) / 2);
                StampWhiteOnto(chip, stamp, ox, oy);
                fitted?.Dispose();
            }
            finally
            {
                font?.Dispose();
            }
        }

        private static void HardenWhiteMask(Bitmap bmp)
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                var stride = Math.Abs(data.Stride);
                var buf = new byte[stride * bmp.Height];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                for (var y = 0; y < bmp.Height; y++)
                {
                    var row = y * stride;
                    for (var x = 0; x < bmp.Width; x++)
                    {
                        var i = row + x * 4;
                        if (buf[i + 3] >= 160 && buf[i + 2] >= 160)
                        {
                            buf[i] = 255; buf[i + 1] = 255; buf[i + 2] = 255; buf[i + 3] = 255;
                        }
                        else
                        {
                            buf[i] = 0; buf[i + 1] = 0; buf[i + 2] = 0; buf[i + 3] = 0;
                        }
                    }
                }
                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            }
            finally { bmp.UnlockBits(data); }
        }

        private static void StampWhiteOnto(Bitmap dest, Bitmap src, int ox, int oy)
        {
            for (var y = 0; y < src.Height; y++)
            {
                var dy = oy + y;
                if (dy < 0 || dy >= dest.Height) continue;
                for (var x = 0; x < src.Width; x++)
                {
                    var dx = ox + x;
                    if (dx < 0 || dx >= dest.Width) continue;
                    if (src.GetPixel(x, y).A < 255) continue;
                    dest.SetPixel(dx, dy, Color.White);
                }
            }
        }

        public static int CountNameBarWhitePixels(string selectPngPath)
        {
            if (!File.Exists(selectPngPath)) return 0;
            using var bmp = new Bitmap(selectPngPath);
            var barH = Math.Min(NameBarHeight + 2, bmp.Height);
            var w = bmp.Width;
            var data = bmp.LockBits(new Rectangle(0, 0, w, barH), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var buf = new byte[Math.Abs(data.Stride) * barH];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                var white = 0;
                for (var y = 0; y < barH; y++)
                for (var x = 0; x < w; x++)
                {
                    var i = y * data.Stride + x * 4;
                    if (buf[i + 3] > 200 && buf[i + 2] > 200 && buf[i + 1] > 200 && buf[i] > 200)
                        white++;
                }
                return white;
            }
            finally { bmp.UnlockBits(data); }
        }
    }
}
