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
                OffsetX = double.IsFinite(OffsetX) ? OffsetX : 0.0,
                OffsetY = double.IsFinite(OffsetY) ? OffsetY : 0.0,
                FlipHorizontal = FlipHorizontal
            };
        }
    }

    public sealed class CssIconBaseRecolor
    {
        public IReadOnlyList<CostumePalettePair> PalettePairs { get; init; } = Array.Empty<CostumePalettePair>();
        public double Hue { get; init; }
        public double Saturation { get; init; }
        public double Brightness { get; init; }
        public double Contrast { get; init; }

        public bool HasAdjust => Hue != 0 || Saturation != 0 || Brightness != 0 || Contrast != 0;
        public bool HasPalette => PalettePairs.Count > 0;
        public bool HasEffect => HasPalette || HasAdjust;
    }

    public sealed class CssIconCharacterItem
    {
        public string Id { get; init; } = "";
        public string FolderPath { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string? BustPath { get; init; }
        public string SelectPath { get; init; } = "";
        public bool IsBeta { get; init; }
        public CssIconBaseRecolor? BaseRecolor { get; init; }
        public bool HasBaseRecolor => BaseRecolor?.HasEffect == true;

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
        public bool ApplyBaseRecolor { get; init; }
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
            "select_chip_src.png",
            "select_src.png",
            "charselect.png",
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
                if (AlternateVoicesPlus.IsVoicesPlusFolder(dir))
                    continue;

                var item = LoadCharacterItem(dir);
                if (item != null)
                    result.Add(item);
            }

            result.Sort((a, b) => string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase));
            return result;
        }

        public static CssIconCharacterItem? LoadCharacterItem(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                return null;

            var id = Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrWhiteSpace(id))
                return null;

            var assetsDir = Path.Combine(folderPath, "assets");
            var displayName = ReadDisplayName(folderPath, id);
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
            var isBeta = ReadIsBeta(folderPath);
            var baseRecolor = LoadBaseRecolor(folderPath);
            return new CssIconCharacterItem
            {
                Id = id,
                FolderPath = folderPath,
                DisplayName = displayName,
                BustPath = bustPath,
                SelectPath = selectPath,
                IsBeta = isBeta,
                BaseRecolor = baseRecolor
            };
        }

        public static CssIconTransform LoadSavedTransform(string folderPath)
        {
            try
            {
                var infoPath = Path.Combine(folderPath, "info.json");
                if (!File.Exists(infoPath))
                    return new CssIconTransform();
                var obj = JObject.Parse(File.ReadAllText(infoPath, Encoding.UTF8));
                if (obj["cssIconTransform"] is JObject t)
                {
                    return new CssIconTransform
                    {
                        Zoom = ReadDouble(t["zoom"]) is > 0 and var z ? z : 1.0,
                        OffsetX = ReadDouble(t["offsetX"]),
                        OffsetY = ReadDouble(t["offsetY"]),
                        FlipHorizontal = t["flipHorizontal"]?.Value<bool>() == true
                    }.Clamp();
                }
            }
            catch { /* ignore */ }
            return new CssIconTransform();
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
            using var recoloredBust = (options.ApplyBaseRecolor && bust != null && character.HasBaseRecolor)
                ? ApplyBaseRecolor(bust, character.BaseRecolor)
                : null;

            using var rendered = RenderChip(donor, recoloredBust ?? bust, options.DisplayLabel, options.Transform);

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
                bust?.Height ?? 0,
                options.Transform);

            BitmapImageCache.InvalidateFile(outSelect);

            // Invalidate legacy sidecar preview cache so Manage Mods refreshes immediately.
            try
            {
                var sidecarPreview = Path.Combine(character.FolderPath, CharacterSelectPreviewService.PreviewFileName);
                if (File.Exists(sidecarPreview))
                {
                    File.Delete(sidecarPreview);
                    BitmapImageCache.InvalidateFile(sidecarPreview);
                }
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

        private static void UpdateInfoJson(string folderPath, string id, string? newDisplayName, int paW, int paH, CssIconTransform? transform = null)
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
            if (transform != null)
            {
                var t = transform.Clamp();
                obj["cssIconTransform"] = new JObject
                {
                    ["zoom"] = Math.Round(t.Zoom, 4),
                    ["offsetX"] = Math.Round(t.OffsetX, 2),
                    ["offsetY"] = Math.Round(t.OffsetY, 2),
                    ["flipHorizontal"] = t.FlipHorizontal
                };
            }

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

        private static bool ReadIsBeta(string folderPath)
        {
            try
            {
                var infoPath = Path.Combine(folderPath, "info.json");
                if (File.Exists(infoPath))
                {
                    var obj = JObject.Parse(File.ReadAllText(infoPath, Encoding.UTF8));
                    var engine = obj["engine"]?.ToString()?.Trim();
                    if (!string.IsNullOrEmpty(engine))
                        return string.Equals(engine, "beta", StringComparison.OrdinalIgnoreCase);
                    if (obj["v09b"] != null && obj["v09b"]!.Type == JTokenType.Boolean)
                        return !obj["v09b"]!.Value<bool>();
                }
            }
            catch { /* ignore */ }
            return true;
        }

        /// <summary>
        /// Reads the character's base costume recolor (paletteSwapPA -> paletteSwap + AdjustColor)
        /// from <c>costumes.json</c>, matching ExpansionSelectBake.paintChipExactMap.
        /// </summary>
        public static CssIconBaseRecolor? LoadBaseRecolor(string folderPath)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                return null;

            var costumesPath = Path.Combine(folderPath, "costumes.json");
            if (!File.Exists(costumesPath))
                return null;

            try
            {
                var token = JToken.Parse(File.ReadAllText(costumesPath, Encoding.UTF8));
                JObject? baseEntry = null;
                if (token is JArray arr)
                {
                    baseEntry = arr.OfType<JObject>().FirstOrDefault(o => o["base"]?.Value<bool>() == true)
                        ?? arr.OfType<JObject>().FirstOrDefault();
                }
                else if (token is JObject root)
                {
                    baseEntry = root;
                }

                if (baseEntry == null)
                    return null;

                var palObj = ExtractNonEmptyPalette(baseEntry["paletteSwapPA"] as JObject)
                    ?? ExtractNonEmptyPalette(baseEntry["paletteSwap"] as JObject);
                var pairs = ParseNonIdentityPairs(palObj);

                var hue = ReadDouble(baseEntry["hue"]);
                var sat = ReadDouble(baseEntry["saturation"]);
                var bri = ReadDouble(baseEntry["brightness"]);
                var con = ReadDouble(baseEntry["contrast"]);

                var recolor = new CssIconBaseRecolor
                {
                    PalettePairs = pairs,
                    Hue = hue,
                    Saturation = sat,
                    Brightness = bri,
                    Contrast = con
                };
                return recolor.HasEffect ? recolor : null;
            }
            catch
            {
                return null;
            }
        }

        private static JObject? ExtractNonEmptyPalette(JObject? pal)
        {
            if (pal == null)
                return null;
            var colors = pal["colors"] as JArray;
            var reps = pal["replacements"] as JArray;
            return colors != null && reps != null && colors.Count > 0 && reps.Count > 0 ? pal : null;
        }

        private static IReadOnlyList<CostumePalettePair> ParseNonIdentityPairs(JObject? pal)
        {
            if (pal == null)
                return Array.Empty<CostumePalettePair>();
            var colors = pal["colors"] as JArray;
            var reps = pal["replacements"] as JArray;
            if (colors == null || reps == null)
                return Array.Empty<CostumePalettePair>();

            var n = Math.Min(colors.Count, reps.Count);
            var list = new List<CostumePalettePair>();
            for (var i = 0; i < n; i++)
            {
                if (!TryParseColorUint(colors[i], out var src)) continue;
                if (!TryParseColorUint(reps[i], out var dst)) continue;
                if ((src & 0x00FFFFFFu) == (dst & 0x00FFFFFFu)) continue;
                list.Add(new CostumePalettePair(src, dst));
            }
            return list;
        }

        private static bool TryParseColorUint(JToken? token, out uint value)
        {
            value = 0;
            if (token == null)
                return false;
            if (token.Type == JTokenType.Integer)
            {
                value = unchecked((uint)token.Value<long>());
                return true;
            }
            var s = token.ToString().Trim();
            if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
                return uint.TryParse(s.AsSpan(2), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out value);
            if (s.StartsWith("#", StringComparison.Ordinal))
                return uint.TryParse(s.AsSpan(1), System.Globalization.NumberStyles.HexNumber, System.Globalization.CultureInfo.InvariantCulture, out value);
            if (long.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var signed))
            {
                value = unchecked((uint)signed);
                return true;
            }
            return false;
        }

        private static double ReadDouble(JToken? token)
        {
            if (token == null) return 0;
            if (token.Type == JTokenType.Float || token.Type == JTokenType.Integer)
                return token.Value<double>();
            return double.TryParse(token.ToString(), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0;
        }

        private const int NearRgbSlack = 12;

        private static readonly double[] FlashContrastDeltaIndex =
        {
            0,0.01,0.02,0.04,0.05,0.06,0.07,0.08,0.1,0.11,0.12,0.14,0.15,0.16,0.17,0.18,0.2,0.21,0.22,0.24,0.25,
            0.27,0.28,0.3,0.32,0.34,0.36,0.38,0.4,0.42,0.44,0.46,0.48,0.5,0.53,0.56,0.59,0.62,0.65,0.68,0.71,0.74,
            0.77,0.8,0.83,0.86,0.89,0.92,0.95,0.98,1,1.06,1.12,1.18,1.24,1.3,1.36,1.42,1.48,1.54,1.6,1.66,1.72,1.78,
            1.84,1.9,1.96,2,2.12,2.25,2.37,2.5,2.62,2.75,2.87,3,3.2,3.4,3.6,3.8,4,4.3,4.7,4.9,5,5.5,6,6.5,6.8,7,7.3,
            7.5,7.8,8,8.4,8.7,9,9.4,9.6,9.8,10
        };

        /// <summary>
        /// Applies the character's base costume palette swap (exact + near-RGB slack=12) and
        /// Flash AdjustColor matrix (brightness/contrast/saturation/hue) to a copy of <paramref name="source"/>.
        /// Caller owns the returned Bitmap.
        /// </summary>
        public static Bitmap ApplyBaseRecolor(Bitmap source, CssIconBaseRecolor? recolor)
        {
            if (source == null)
                throw new ArgumentNullException(nameof(source));

            var copy = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(copy))
            {
                g.Clear(Color.Transparent);
                g.CompositingMode = CompositingMode.SourceCopy;
                g.DrawImage(source, 0, 0, source.Width, source.Height);
            }

            if (recolor == null || !recolor.HasEffect)
                return copy;

            var rect = new Rectangle(0, 0, copy.Width, copy.Height);
            var data = copy.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            try
            {
                var stride = Math.Abs(data.Stride);
                var buf = new byte[stride * copy.Height];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);

                if (recolor.HasPalette)
                    ApplyPaletteSwapBgra(buf, copy.Width, copy.Height, stride, recolor.PalettePairs);

                if (recolor.HasAdjust)
                {
                    var m = BuildFlashAdjustColorMatrix(recolor.Brightness, recolor.Contrast, recolor.Saturation, recolor.Hue);
                    ApplyColorMatrixBgra(buf, copy.Width, copy.Height, stride, m);
                }

                Marshal.Copy(buf, 0, data.Scan0, buf.Length);
            }
            finally
            {
                copy.UnlockBits(data);
            }

            return copy;
        }

        private static void ApplyPaletteSwapBgra(byte[] buf, int width, int height, int stride, IReadOnlyList<CostumePalettePair> pairs)
        {
            var map = new Dictionary<int, uint>();
            var srcR = new List<int>();
            var srcG = new List<int>();
            var srcB = new List<int>();
            var srcDst = new List<uint>();

            foreach (var p in pairs)
            {
                var srcRgb = (int)(p.SourceArgb & 0x00FFFFFFu);
                if (srcRgb == (int)(p.ReplacementArgb & 0x00FFFFFFu))
                    continue;
                if (!map.ContainsKey(srcRgb))
                {
                    srcR.Add((srcRgb >> 16) & 0xFF);
                    srcG.Add((srcRgb >> 8) & 0xFF);
                    srcB.Add(srcRgb & 0xFF);
                    srcDst.Add(p.ReplacementArgb);
                }
                map[srcRgb] = p.ReplacementArgb;
            }

            var srcCount = srcDst.Count;
            if (srcCount == 0)
                return;

            var resolved = new Dictionary<int, long>();
            var slack3 = NearRgbSlack * 3;

            for (var y = 0; y < height; y++)
            {
                var row = y * stride;
                for (var x = 0; x < width; x++)
                {
                    var i = row + x * 4;
                    if (buf[i + 3] < 8)
                        continue;

                    var pb = buf[i];
                    var pg = buf[i + 1];
                    var pr = buf[i + 2];
                    var rgb = (pr << 16) | (pg << 8) | pb;

                    if (map.TryGetValue(rgb, out var dst))
                    {
                        WriteRemappedPixel(buf, i, dst);
                        continue;
                    }

                    if (resolved.TryGetValue(rgb, out var cached))
                    {
                        if (cached >= 0)
                            WriteRemappedPixel(buf, i, (uint)cached);
                        continue;
                    }

                    var bestD = slack3 + 1;
                    uint bestDst = 0;
                    for (var j = 0; j < srcCount; j++)
                    {
                        var dr = Math.Abs(pr - srcR[j]);
                        if (dr >= bestD) continue;
                        var dg = Math.Abs(pg - srcG[j]);
                        if (dr + dg >= bestD) continue;
                        var db = Math.Abs(pb - srcB[j]);
                        var d = dr + dg + db;
                        if (d < bestD)
                        {
                            bestD = d;
                            bestDst = srcDst[j];
                        }
                    }

                    if (bestD > slack3)
                    {
                        resolved[rgb] = -1;
                        continue;
                    }

                    resolved[rgb] = bestDst;
                    WriteRemappedPixel(buf, i, bestDst);
                }
            }
        }

        private static void WriteRemappedPixel(byte[] buf, int i, uint dst)
        {
            buf[i] = (byte)(dst & 0xFF);
            buf[i + 1] = (byte)((dst >> 8) & 0xFF);
            buf[i + 2] = (byte)((dst >> 16) & 0xFF);
            var a = (byte)((dst >> 24) & 0xFF);
            if (a != 0)
                buf[i + 3] = a;
        }

        private static double[,] BuildFlashAdjustColorMatrix(double brightness, double contrast, double saturation, double hueDeg)
        {
            // Exact fl.motion.AdjustColor order: B * C * S * H (append multiplication).
            var m = Identity5();

            if (brightness != 0)
            {
                var b = Identity5();
                b[0, 4] = brightness;
                b[1, 4] = brightness;
                b[2, 4] = brightness;
                m = Multiply5(m, b);
            }

            if (contrast != 0)
            {
                var clamped = Math.Clamp(contrast, -100.0, 100.0);
                double x;
                if (clamped > 0)
                    x = FlashContrastDeltaIndex[Math.Clamp((int)clamped, 0, 100)] * 127.0 + 127.0;
                else
                    x = clamped / 100.0 * 127.0 + 127.0;

                var offset = 0.5 * (127.0 - x);
                var scale = x / 127.0;
                var c = Identity5();
                c[0, 0] = scale;
                c[1, 1] = scale;
                c[2, 2] = scale;
                c[0, 4] = offset;
                c[1, 4] = offset;
                c[2, 4] = offset;
                m = Multiply5(m, c);
            }

            if (saturation != 0)
            {
                var sVal = saturation > 0
                    ? 1.0 + 3.0 * saturation / 100.0
                    : saturation / 100.0 + 1.0;
                var inv = 1.0 - sVal;
                const double lr = 0.3086, lg = 0.6094, lb = 0.0820;
                var s = Identity5();
                s[0, 0] = inv * lr + sVal; s[0, 1] = inv * lg;        s[0, 2] = inv * lb;
                s[1, 0] = inv * lr;        s[1, 1] = inv * lg + sVal; s[1, 2] = inv * lb;
                s[2, 0] = inv * lr;        s[2, 1] = inv * lg;        s[2, 2] = inv * lb + sVal;
                m = Multiply5(m, s);
            }

            if (hueDeg != 0)
            {
                var rad = hueDeg * Math.PI / 180.0;
                var cos = Math.Cos(rad);
                var sin = Math.Sin(rad);
                const double lr = 0.213, lg = 0.715, lb = 0.072;
                var h = Identity5();
                h[0, 0] = lr + cos * (1.0 - lr) + sin * (-lr);
                h[0, 1] = lg + cos * (-lg)      + sin * (-lg);
                h[0, 2] = lb + cos * (-lb)      + sin * (1.0 - lb);
                h[1, 0] = lr + cos * (-lr)      + sin * 0.143;
                h[1, 1] = lg + cos * (1.0 - lg) + sin * 0.140;
                h[1, 2] = lb + cos * (-lb)      + sin * (-0.283);
                h[2, 0] = lr + cos * (-lr)      + sin * (-(1.0 - lr));
                h[2, 1] = lg + cos * (-lg)      + sin * lg;
                h[2, 2] = lb + cos * (1.0 - lb) + sin * lb;
                m = Multiply5(m, h);
            }

            return m;
        }

        private static double[,] Identity5()
        {
            var m = new double[5, 5];
            for (var i = 0; i < 5; i++)
                m[i, i] = 1.0;
            return m;
        }

        private static double[,] Multiply5(double[,] a, double[,] b)
        {
            var r = new double[5, 5];
            for (var row = 0; row < 5; row++)
                for (var col = 0; col < 5; col++)
                {
                    var sum = 0.0;
                    for (var k = 0; k < 5; k++)
                        sum += a[row, k] * b[k, col];
                    r[row, col] = sum;
                }
            return r;
        }

        private static void ApplyColorMatrixBgra(byte[] buf, int width, int height, int stride, double[,] m)
        {
            for (var y = 0; y < height; y++)
            {
                var row = y * stride;
                for (var x = 0; x < width; x++)
                {
                    var i = row + x * 4;
                    if (buf[i + 3] == 0)
                        continue;

                    var b = (double)buf[i];
                    var g = (double)buf[i + 1];
                    var r = (double)buf[i + 2];

                    var nr = m[0, 0] * r + m[0, 1] * g + m[0, 2] * b + m[0, 4];
                    var ng = m[1, 0] * r + m[1, 1] * g + m[1, 2] * b + m[1, 4];
                    var nb = m[2, 0] * r + m[2, 1] * g + m[2, 2] * b + m[2, 4];

                    buf[i + 2] = (byte)Math.Clamp((int)Math.Round(nr), 0, 255);
                    buf[i + 1] = (byte)Math.Clamp((int)Math.Round(ng), 0, 255);
                    buf[i] = (byte)Math.Clamp((int)Math.Round(nb), 0, 255);
                }
            }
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
                        var totalH = lineStep * (lineCount - 1) + px * 0.96f;
                        if (maxW <= innerW && totalH <= innerH - 12f)
                            bestPx = px;
                        else
                            break;
                    }

                    using var font = new Font(fontName, bestPx, FontStyle.Bold, GraphicsUnit.Pixel);
                    var lineStepFinal = bestPx * 0.84f;
                    var midY = innerTop + innerH * 0.5f - bestPx * 0.04f;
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
