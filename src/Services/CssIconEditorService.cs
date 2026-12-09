using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    public sealed class CssIconTransform
    {
        public double Zoom { get; set; } = 1.0;
        public double OffsetX { get; set; }
        public double OffsetY { get; set; }
        public bool FlipHorizontal { get; set; }

        public CssIconTransform Clamp()
        {
            return new CssIconTransform
            {
                Zoom = Math.Clamp(double.IsFinite(Zoom) ? Zoom : 1.0, 0.25, 4.0),
                OffsetX = Math.Clamp(double.IsFinite(OffsetX) ? OffsetX : 0.0, -400.0, 400.0),
                OffsetY = Math.Clamp(double.IsFinite(OffsetY) ? OffsetY : 0.0, -400.0, 400.0),
                FlipHorizontal = FlipHorizontal
            };
        }
    }

    public sealed class CssIconCharacterItem
    {
        public string Id { get; init; } = "";
        public string FolderPath { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string? BustPath { get; init; }
        public string SelectPath { get; init; } = "";

        public string Label =>
            string.Equals(DisplayName, Id, StringComparison.OrdinalIgnoreCase)
                ? DisplayName
                : $"{DisplayName}  ({Id})";
    }

    public sealed class CssIconSaveOptions
    {
        public string DisplayLabel { get; init; } = "";
        public string? CustomBustPath { get; init; }
        public bool ReplaceCharselect { get; init; }
        public bool UpdateInfoDisplayName { get; init; }
        public CssIconTransform Transform { get; init; } = new();
    }

    /// <summary>
    /// Renders and saves 352×352 SSF2 Shell CSS chips (matching ExpansionSelectFromHead.as):
    /// donor 44×44 select.png scaled ×8 nearest-neighbor, bust masked into the (16, 104, 320, 232)
    /// blue plate with user zoom/pan/flip, and auto-sized uppercase nameplate in the dark top bar.
    /// </summary>
    public static class CssIconEditorService
    {
        public const int ChipSize = 352;
        public const int DonorBaseSize = 44;
        public const int PlateX = 2;
        public const int PlateY = 13;
        public const int PlateW = 40;
        public const int PlateH = 29;
        public const double RefNameY = 0;
        public const double RefNameH = 13;
        public const double BarPad = 1;
        public const double BarInnerW = 42;
        public const double NameFontMaxAt44 = 8.0;
        public const int NameWrapLetters = 12;

        private static readonly string[] BustCandidates =
        {
            "charselect.png",
            "select_src.png",
            "cssp.png"
        };

        public static List<CssIconCharacterItem> ListExpansionCharacters(string shellRoot)
        {
            var result = new List<CssIconCharacterItem>();
            if (string.IsNullOrWhiteSpace(shellRoot))
                return result;

            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            if (!Directory.Exists(charRoot))
                return result;

            foreach (var dir in Directory.EnumerateDirectories(charRoot))
            {
                var id = Path.GetFileName(dir);
                if (string.IsNullOrWhiteSpace(id) || id.StartsWith("_", StringComparison.Ordinal) || id.StartsWith(".", StringComparison.Ordinal))
                    continue;

                var assetsDir = Path.Combine(dir, "assets");
                var displayName = ReadDisplayName(dir, id);
                string? bustPath = null;
                foreach (var candidate in BustCandidates)
                {
                    var p = Path.Combine(assetsDir, candidate);
                    if (File.Exists(p))
                    {
                        bustPath = p;
                        break;
                    }
                }

                var selectPath = Path.Combine(assetsDir, CssSelectChipPng.SelectFileName);
                result.Add(new CssIconCharacterItem
                {
                    Id = id,
                    FolderPath = dir,
                    DisplayName = displayName,
                    BustPath = bustPath,
                    SelectPath = selectPath
                });
            }

            result.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            return result;
        }

        public static string? ResolveTemplatePath(string shellRoot)
        {
            if (!string.IsNullOrWhiteSpace(shellRoot))
            {
                var rel = CssSelectChipPng.DonorSelectRelative.Replace('/', Path.DirectorySeparatorChar);
                var fromShell = Path.Combine(shellRoot, rel);
                if (File.Exists(fromShell))
                    return fromShell;

                var fromBuild = Path.Combine(shellRoot, "Build", rel);
                if (File.Exists(fromBuild))
                    return fromBuild;

                var fromLegacy = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot), "_ui_tpl_donor", "select.png");
                if (File.Exists(fromLegacy))
                    return fromLegacy;
            }

            return CssSelectChipPng.ResolveDonorSelectBase(shellRoot ?? "");
        }

        /// <summary>Loads an image without holding a file lock on disk.</summary>
        public static Bitmap LoadBitmapUnlocked(string path)
        {
            var bytes = File.ReadAllBytes(path);
            using var ms = new MemoryStream(bytes);
            using var img = Image.FromStream(ms, useEmbeddedColorManagement: false, validateImageData: false);
            var copy = new Bitmap(img.Width, img.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(copy))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(img, 0, 0, img.Width, img.Height);
            }
            return copy;
        }

        /// <summary>
        /// Renders the 352×352 CSS chip using the donor select.png chrome, masked bust, and nameplate.
        /// Caller owns the returned Bitmap.
        /// </summary>
        public static Bitmap RenderChip(Bitmap donorTemplate, Bitmap? bustImage, string label, CssIconTransform? transform = null)
        {
            if (donorTemplate == null)
                throw new ArgumentNullException(nameof(donorTemplate));

            var t = (transform ?? new CssIconTransform()).Clamp();
            var chip = new Bitmap(ChipSize, ChipSize, PixelFormat.Format32bppArgb);

            using var g = Graphics.FromImage(chip);
            g.Clear(Color.Transparent);
            g.SmoothingMode = SmoothingMode.None;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;

            // 1) Nearest-neighbor scale donor chrome (44×44 -> 352×352) to keep crisp edges.
            g.DrawImage(
                donorTemplate,
                new Rectangle(0, 0, ChipSize, ChipSize),
                new Rectangle(0, 0, donorTemplate.Width, donorTemplate.Height),
                GraphicsUnit.Pixel);

            // 2) Portrait plate mask: matches ExpansionSelectFromHead (2, 13, 40, 29) × 8 = (16, 104, 320, 232).
            var plate = GetPlateRect(ChipSize, ChipSize);

            if (bustImage != null && bustImage.Width > 0 && bustImage.Height > 0)
            {
                var art = FindOpaqueBounds(bustImage, alphaThreshold: 8);
                if (art.Width < 2 || art.Height < 2)
                    art = new Rectangle(0, 0, bustImage.Width, bustImage.Height);

                var baseScale = Math.Max(
                    plate.Width / (double)Math.Max(1, art.Width),
                    plate.Height / (double)Math.Max(1, art.Height));
                var scale = baseScale * t.Zoom;

                var dw = art.Width * scale;
                var dh = art.Height * scale;
                var centerX = plate.X + plate.Width * 0.5 + t.OffsetX;
                var centerY = plate.Y + plate.Height * 0.5 + t.OffsetY;

                var state = g.Save();
                try
                {
                    g.SetClip(plate, CombineMode.Replace);
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.CompositingQuality = CompositingQuality.HighQuality;

                    if (t.FlipHorizontal)
                    {
                        g.TranslateTransform((float)centerX, (float)centerY);
                        g.ScaleTransform(-1f, 1f);
                        g.TranslateTransform((float)-centerX, (float)-centerY);
                    }

                    var dx = centerX - dw * 0.5 - art.X * scale;
                    var dy = centerY - dh * 0.5 - art.Y * scale;
                    var destRect = new RectangleF(
                        (float)dx,
                        (float)dy,
                        (float)(bustImage.Width * scale),
                        (float)(bustImage.Height * scale));

                    using var attrs = new ImageAttributes();
                    attrs.SetWrapMode(WrapMode.TileFlipXY);
                    g.DrawImage(
                        bustImage,
                        new[]
                        {
                            new PointF(destRect.Left, destRect.Top),
                            new PointF(destRect.Right, destRect.Top),
                            new PointF(destRect.Left, destRect.Bottom)
                        },
                        new RectangleF(0, 0, bustImage.Width, bustImage.Height),
                        GraphicsUnit.Pixel,
                        attrs);
                }
                finally
                {
                    g.Restore(state);
                }
            }

            // 3) Nameplate text in the top dark bar.
            DrawNameplate(g, ChipSize, label);

            return chip;
        }

        public static Rectangle GetPlateRect(int width, int height)
        {
            return new Rectangle(
                (int)Math.Round(PlateX * width / (double)DonorBaseSize),
                (int)Math.Round(PlateY * height / (double)DonorBaseSize),
                (int)Math.Round(PlateW * width / (double)DonorBaseSize),
                (int)Math.Round(PlateH * height / (double)DonorBaseSize));
        }

        public static string NormalizeNameplateLabel(string? label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return "";
            var cleaned = label.Replace('_', ' ').Trim().ToUpperInvariant();
            return Regex.Replace(cleaned, @"\s+", " ");
        }

        /// <summary>
        /// Splits a nameplate label into explicit lines wherever the user enters a double space
        /// (two or more consecutive spaces) or a newline. Returns an empty array for blank input.
        /// </summary>
        public static string[] SplitNameplateLines(string? label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return Array.Empty<string>();

            var cleaned = label
                .Replace("\r\n", "\n")
                .Replace('\r', '\n')
                .Replace('_', ' ')
                .Trim()
                .ToUpperInvariant();

            return Regex.Split(cleaned, @" {2,}|\n+")
                .Select(line => Regex.Replace(line.Trim(), @"\s+", " "))
                .Where(line => !string.IsNullOrEmpty(line))
                .ToArray();
        }

        private static string? NormalizeInfoDisplayName(string? label)
        {
            if (string.IsNullOrWhiteSpace(label))
                return null;
            return Regex.Replace(label.Trim(), @"\s+", " ");
        }

        /// <summary>
        /// Saves the rendered 352×352 select.png and optionally replaces assets/charselect.png
        /// and updates info.json's display name (plus marks selectFromHead so SSF2 won't overwrite it).
        /// </summary>
        public static string SaveCssIcon(string shellRoot, CssIconCharacterItem character, CssIconSaveOptions options)
        {
            if (character == null)
                throw new ArgumentNullException(nameof(character));
            if (options == null)
                throw new ArgumentNullException(nameof(options));

            var templatePath = ResolveTemplatePath(shellRoot);
            if (string.IsNullOrWhiteSpace(templatePath) || !File.Exists(templatePath))
                throw new FileNotFoundException("Donor select.png template not found (data/ssf2mm/templates/select.png).");

            var assetsDir = Path.Combine(character.FolderPath, "assets");
            Directory.CreateDirectory(assetsDir);

            var bustSourcePath = !string.IsNullOrWhiteSpace(options.CustomBustPath) && File.Exists(options.CustomBustPath)
                ? options.CustomBustPath
                : character.BustPath;

            using var donor = LoadBitmapUnlocked(templatePath);
            using var bust = !string.IsNullOrWhiteSpace(bustSourcePath) && File.Exists(bustSourcePath)
                ? LoadBitmapUnlocked(bustSourcePath)
                : null;

            using var rendered = RenderChip(donor, bust, options.DisplayLabel, options.Transform);

            var outSelect = Path.Combine(assetsDir, CssSelectChipPng.SelectFileName);
            SaveBitmapAtomic(rendered, outSelect);

            if (options.ReplaceCharselect && !string.IsNullOrWhiteSpace(options.CustomBustPath) && File.Exists(options.CustomBustPath))
            {
                var charselectPath = Path.Combine(assetsDir, "charselect.png");
                var srcFull = Path.GetFullPath(options.CustomBustPath);
                var dstFull = Path.GetFullPath(charselectPath);
                if (!string.Equals(srcFull, dstFull, StringComparison.OrdinalIgnoreCase))
                {
                    if (bust != null)
                        SaveBitmapAtomic(bust, charselectPath);
                }
            }

            UpdateInfoJson(
                character.FolderPath,
                character.Id,
                options.UpdateInfoDisplayName ? NormalizeInfoDisplayName(options.DisplayLabel) : null,
                bust?.Width ?? 0,
                bust?.Height ?? 0);

            // Invalidate legacy sidecar preview cache so Manage Mods refreshes immediately.
            try
            {
                var sidecarPreview = Path.Combine(character.FolderPath, CharacterSelectPreviewService.PreviewFileName);
                if (File.Exists(sidecarPreview))
                    File.Delete(sidecarPreview);
            }
            catch { /* ignore */ }

            return outSelect;
        }

        private static void SaveBitmapAtomic(Bitmap bmp, string targetPath)
        {
            var dir = Path.GetDirectoryName(targetPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            var tmp = targetPath + ".tmp." + Guid.NewGuid().ToString("N");
            try
            {
                bmp.Save(tmp, ImageFormat.Png);
                File.Move(tmp, targetPath, overwrite: true);
            }
            finally
            {
                try
                {
                    if (File.Exists(tmp))
                        File.Delete(tmp);
                }
                catch { /* ignore */ }
            }
        }

        private static void UpdateInfoJson(string folderPath, string id, string? newDisplayName, int paW, int paH)
        {
            var infoPath = Path.Combine(folderPath, "info.json");
            JObject obj;
            if (File.Exists(infoPath))
            {
                try
                {
                    obj = JObject.Parse(File.ReadAllText(infoPath, Encoding.UTF8));
                }
                catch
                {
                    obj = new JObject();
                }
            }
            else
            {
                obj = new JObject();
            }

            if (!string.IsNullOrWhiteSpace(newDisplayName))
            {
                obj["name"] = newDisplayName;
                if (obj["displayName"] != null)
                    obj["displayName"] = newDisplayName;
            }

            obj["selectFromHead"] = $"id={id} pa={paW}x{paH}";

            var tmp = infoPath + ".tmp." + Guid.NewGuid().ToString("N");
            try
            {
                File.WriteAllText(tmp, obj.ToString(Formatting.Indented) + Environment.NewLine, new UTF8Encoding(false));
                File.Move(tmp, infoPath, overwrite: true);
            }
            finally
            {
                try
                {
                    if (File.Exists(tmp))
                        File.Delete(tmp);
                }
                catch { /* ignore */ }
            }
        }

        private static string ReadDisplayName(string folderPath, string fallbackId)
        {
            try
            {
                var infoPath = Path.Combine(folderPath, "info.json");
                if (File.Exists(infoPath))
                {
                    var obj = JObject.Parse(File.ReadAllText(infoPath, Encoding.UTF8));
                    var name = obj["name"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(name))
                        return name;
                    var legacy = obj["displayName"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(legacy))
                        return legacy;
                }
            }
            catch { /* ignore */ }

            try
            {
                var nameTxt = Path.Combine(folderPath, "assets", CssSelectChipPng.NameFileName);
                if (File.Exists(nameTxt))
                {
                    var text = File.ReadAllText(nameTxt, Encoding.UTF8).Trim();
                    if (!string.IsNullOrWhiteSpace(text))
                        return text;
                }
            }
            catch { /* ignore */ }

            return fallbackId;
        }

        public static Rectangle FindOpaqueBounds(Bitmap bmp, byte alphaThreshold = 8)
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                var stride = Math.Abs(data.Stride);
                var buf = new byte[stride * bmp.Height];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                var minX = bmp.Width;
                var minY = bmp.Height;
                var maxX = -1;
                var maxY = -1;

                for (var y = 0; y < bmp.Height; y++)
                {
                    var row = y * stride;
                    for (var x = 0; x < bmp.Width; x++)
                    {
                        if (buf[row + x * 4 + 3] > alphaThreshold)
                        {
                            if (x < minX) minX = x;
                            if (x > maxX) maxX = x;
                            if (y < minY) minY = y;
                            if (y > maxY) maxY = y;
                        }
                    }
                }

                if (maxX < minX || maxY < minY)
                    return Rectangle.Empty;

                return new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private static string ResolveNameplateFontFamily()
        {
            try
            {
                using var fc = new InstalledFontCollection();
                foreach (var preferred in new[] { "Franklin Gothic Demi", "Franklin Gothic Heavy", "Arial Black", "Impact", "Segoe UI" })
                {
                    if (fc.Families.Any(f => string.Equals(f.Name, preferred, StringComparison.OrdinalIgnoreCase)))
                        return preferred;
                }
            }
            catch { /* ignore */ }
            return "Arial";
        }

        private static void DrawNameplate(Graphics g, int chipSize, string? rawLabel)
        {
            var explicitLines = SplitNameplateLines(rawLabel);
            if (explicitLines.Length == 0)
                return;

            var n = chipSize / (double)DonorBaseSize;
            var barX = (float)(BarPad * n);
            var barY = (float)(RefNameY * n);
            var barW = (float)(BarInnerW * n);
            var barH = (float)(RefNameH * n);
            var gutter = (float)Math.Max(6.0, n * 1.25);
            var pad = (float)Math.Max(3.0, n * 0.5);
            var innerW = Math.Max(4f, barW - gutter * 2f);
            // Dark navy band sits inside y=2..12 at 44px scale (y=16..104 at 352px).
            var innerTop = (float)(2.0 * n);
            var innerH = Math.Max(4f, barH - innerTop);

            var fontName = ResolveNameplateFontFamily();
            var maxFontPx = (float)Math.Max(12.0, Math.Round(NameFontMaxAt44 * n));

            using var sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.Alignment = StringAlignment.Center;
            sf.LineAlignment = StringAlignment.Center;
            sf.FormatFlags |= StringFormatFlags.NoWrap;

            var state = g.Save();
            try
            {
                g.SetClip(new RectangleF(barX, innerTop, barW, innerH), CombineMode.Replace);
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.SmoothingMode = SmoothingMode.HighQuality;

                string[] linesToDraw;
                if (explicitLines.Length >= 2)
                {
                    linesToDraw = explicitLines;
                }
                else
                {
                    var text = explicitLines[0];
                    var words = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    var letters = text.Replace(" ", "").Length;
                    var firstLen = words.Length > 0 ? Regex.Replace(words[0], @"[^A-Z0-9]", "").Length : 0;

                    var wrap = false;
                    if (words.Length >= 2 && firstLen >= 4)
                    {
                        using var probeFont = new Font(fontName, maxFontPx, FontStyle.Bold, GraphicsUnit.Pixel);
                        var singleSize = g.MeasureString(text, probeFont, int.MaxValue, sf);
                        wrap = singleSize.Width > innerW - pad || letters >= NameWrapLetters;
                    }

                    linesToDraw = wrap
                        ? new[] { words[0], string.Join(" ", words.Skip(1)) }
                        : new[] { text };
                }

                if (linesToDraw.Length >= 2)
                {
                    var lineCount = linesToDraw.Length;
                    var minPx = lineCount > 2 ? 8f : 12f;
                    var bestPx = minPx;
                    for (var px = minPx; px <= maxFontPx; px += 1f)
                    {
                        using var f = new Font(fontName, px, FontStyle.Bold, GraphicsUnit.Pixel);
                        var maxW = 0f;
                        foreach (var line in linesToDraw)
                        {
                            var s = g.MeasureString(line, f, int.MaxValue, sf);
                            if (s.Width > maxW)
                                maxW = s.Width;
                        }
                        var lineStep = px * 0.84f;
                        var totalH = lineStep * (lineCount - 1) + px * 0.92f;
                        if (maxW <= innerW && totalH <= innerH - 6f)
                            bestPx = px;
                        else
                            break;
                    }

                    using var font = new Font(fontName, bestPx, FontStyle.Bold, GraphicsUnit.Pixel);
                    var lineStepFinal = bestPx * 0.84f;
                    var midY = innerTop + innerH * 0.5f;
                    var firstCenterY = midY - lineStepFinal * (lineCount - 1) * 0.5f;
                    for (var i = 0; i < lineCount; i++)
                    {
                        var cy = firstCenterY + i * lineStepFinal;
                        var rect = new RectangleF(barX + gutter, cy - bestPx * 0.55f, innerW, bestPx * 1.1f);
                        DrawTextFitX(g, linesToDraw[i], font, rect, sf);
                    }
                    return;
                }

                // Single-line: shrink font to fit width + height; if still wider, gently scale X.
                var singleText = linesToDraw[0];
                var chosenPx = maxFontPx;
                for (var px = maxFontPx; px >= 16f; px -= 1f)
                {
                    using var f = new Font(fontName, px, FontStyle.Bold, GraphicsUnit.Pixel);
                    var sz = g.MeasureString(singleText, f, int.MaxValue, sf);
                    if (sz.Width <= innerW && sz.Height <= innerH * 1.05f)
                    {
                        chosenPx = px;
                        break;
                    }
                    chosenPx = px;
                }

                using var singleFont = new Font(fontName, chosenPx, FontStyle.Bold, GraphicsUnit.Pixel);
                var targetRect = new RectangleF(barX + gutter, innerTop, innerW, innerH);
                DrawTextFitX(g, singleText, singleFont, targetRect, sf);
            }
            finally
            {
                g.Restore(state);
            }
        }

        private static void DrawTextFitX(Graphics g, string text, Font font, RectangleF rect, StringFormat sf)
        {
            var measured = g.MeasureString(text, font, int.MaxValue, sf);
            var cx = rect.X + rect.Width * 0.5f;
            var cy = rect.Y + rect.Height * 0.5f;
            var scaleX = measured.Width > rect.Width && measured.Width > 1f
                ? rect.Width / measured.Width
                : 1f;

            var s = g.Save();
            try
            {
                if (scaleX < 0.999f)
                {
                    g.TranslateTransform(cx, cy);
                    g.ScaleTransform(scaleX, 1f);
                    g.TranslateTransform(-cx, -cy);
                }

                using var brush = new SolidBrush(Color.White);
                g.DrawString(text, font, brush, new PointF(cx, cy), sf);
            }
            finally
            {
                g.Restore(s);
            }
        }
    }
}
