using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Sandbox workshop <c>render.png</c> → trimmed natural PA (<c>charselect</c> / <c>select_src</c>).
    /// Crops clear and near-black padding (Peach bottom gap).
    /// </summary>
    public static class SandboxRenderPa
    {
        public const string RenderFileName = "render.png";

        /// <summary>
        /// Read workshop <c>render.png</c>, trim near-black gaps, write <c>assets/charselect.png</c> + <c>select_src.png</c>.
        /// Does not leave <c>render.png</c> in the expansion folder (workshop-only source).
        /// </summary>
        public static int InstallFromWorkshop(string sourceDir, string destDir)
        {
            if (string.IsNullOrWhiteSpace(sourceDir) || string.IsNullOrWhiteSpace(destDir))
                return 0;
            if (!Directory.Exists(sourceDir) || !Directory.Exists(destDir))
                return 0;
            var src = Path.Combine(sourceDir, RenderFileName);
            if (!File.Exists(src))
                return 0;
            byte[] trimmed;
            try
            {
                trimmed = TrimNearBlackPng(File.ReadAllBytes(src));
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[render_pa] trim fail {ex.Message}");
                return 0;
            }
            if (trimmed == null || trimmed.Length < 32)
                return 0;

            var assets = Path.Combine(destDir, "assets");
            Directory.CreateDirectory(assets);
            var n = 0;
            try
            {
                File.WriteAllBytes(Path.Combine(assets, "charselect.png"), trimmed);
                n++;
            }
            catch { /* locked */ }
            try
            {
                File.WriteAllBytes(Path.Combine(assets, "select_src.png"), trimmed);
                n++;
            }
            catch { /* locked */ }
            // Drop any leftover assets/render.png from older installs.
            try
            {
                var stray = Path.Combine(assets, RenderFileName);
                if (File.Exists(stray))
                    File.Delete(stray);
            }
            catch { /* locked */ }
            if (n > 0)
                DebugLogger.Log($"[render_pa] id={Path.GetFileName(destDir)} files={n}");
            return n;
        }

        /// <summary>Crop to non-clear / non-near-black art (same idea as Flash <c>trimToPortraitArt</c>).</summary>
        public static byte[] TrimNearBlackPng(byte[] pngBytes)
        {
            if (pngBytes == null || pngBytes.Length < 32)
                return pngBytes ?? Array.Empty<byte>();
            using var input = new MemoryStream(pngBytes);
            using var src = new Bitmap(input);
            var box = ArtBounds(src);
            if (box.Width < 2 || box.Height < 2)
                return pngBytes;
            if (box.X <= 0 && box.Y <= 0 && box.Right >= src.Width && box.Bottom >= src.Height)
                return pngBytes;

            using var crop = new Bitmap(box.Width, box.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(crop))
            {
                g.Clear(Color.Transparent);
                g.DrawImage(src, new Rectangle(0, 0, box.Width, box.Height), box, GraphicsUnit.Pixel);
            }
            using var output = new MemoryStream();
            crop.Save(output, ImageFormat.Png);
            return output.ToArray();
        }

        public static Rectangle ArtBounds(Bitmap bmp)
        {
            if (bmp == null || bmp.Width < 1 || bmp.Height < 1)
                return Rectangle.Empty;
            var minX = bmp.Width;
            var minY = bmp.Height;
            var maxX = -1;
            var maxY = -1;
            var stepX = Math.Max(1, bmp.Width / 96);
            var stepY = Math.Max(1, bmp.Height / 96);
            for (var y = 0; y < bmp.Height; y += stepY)
            {
                for (var x = 0; x < bmp.Width; x += stepX)
                {
                    if (!IsPortraitArt(bmp.GetPixel(x, y)))
                        continue;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < minX || maxY < minY)
                return new Rectangle(0, 0, bmp.Width, bmp.Height);
            minX = Math.Max(0, minX - stepX);
            minY = Math.Max(0, minY - stepY);
            maxX = Math.Min(bmp.Width - 1, maxX + stepX);
            maxY = Math.Min(bmp.Height - 1, maxY + stepY);
            return Rectangle.FromLTRB(minX, minY, maxX + 1, maxY + 1);
        }

        private static bool IsPortraitArt(Color c)
        {
            if (c.A <= 12)
                return false;
            return c.R >= 18 || c.G >= 18 || c.B >= 18;
        }
    }
}
