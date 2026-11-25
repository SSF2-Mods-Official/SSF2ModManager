using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    public sealed class ExpansionAssetSlot
    {
        public ExpansionAssetSlot(string key, string displayName, string linkage)
        {
            Key = key;
            DisplayName = displayName;
            Linkage = linkage;
        }

        public string Key { get; }
        public string DisplayName { get; }
        /// <summary>Primary linkage in assets.swf (empty for virtual pa).</summary>
        public string Linkage { get; }
        public override string ToString() => DisplayName;
    }

    public sealed class FighterBitmapRow
    {
        public FighterBitmapRow(int characterId, int width, int height, byte[]? bgra)
        {
            CharacterId = characterId;
            Width = width;
            Height = height;
            Bgra = bgra;
        }

        public int CharacterId { get; }
        public int Width { get; }
        public int Height { get; }
        public byte[]? Bgra { get; }
        public long Area => (long)Width * Height;
        public string Label => CharacterId + "  " + Width + "×" + Height;
        public override string ToString() => Label;
    }

    public sealed class ExpansionAssetPackRow
    {
        public ExpansionAssetPackRow(string id, string displayName, string folder)
        {
            Id = id;
            DisplayName = displayName;
            Folder = folder;
        }

        public string Id { get; }
        public string DisplayName { get; }
        public string Folder { get; }
        public override string ToString() =>
            string.IsNullOrWhiteSpace(DisplayName) || DisplayName.Equals(Id, StringComparison.OrdinalIgnoreCase)
                ? Id
                : DisplayName + " (" + Id + ")";
    }

    /// <summary>
    /// Preview and inject CSS / PA / stock art in an expansion <c>assets.swf</c>.
    /// </summary>
    public static class ExpansionAssetsEditor
    {
        public static readonly string[] SharedPaLinkages =
        {
            "cssp", "classic", "classic_trophy", "allstar", "charselect"
        };

        public static readonly string[] PortraitModeLinkages =
        {
            "cssp", "classic", "classic_trophy", "allstar", "event"
        };

        /// <summary>Four author-facing editor modes (human labels).</summary>
        private static readonly (string Key, string Display, string Linkage)[] EditorModes =
        {
            ("select", "CSS select", "select"),
            ("icon", "Series icon", "icon"),
            ("portrait", "Portrait (classic / event / allstar / trophy)", "cssp"),
            ("stock", "Stock icon", "stock"),
        };

        private static readonly (string Key, string Display, string Linkage)[] KnownSlots =
        {
            ("select", "CSS select", "select"),
            ("icon", "Series icon", "icon"),
            ("portrait", "Portrait (classic / event / allstar / trophy)", "cssp"),
            ("stock", "Stock icon", "stock"),
        };

        public static string AssetsPath(string characterFolder) =>
            Path.Combine(characterFolder, "assets.swf");

        public static string? FighterSwfPath(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return null;
            var id = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            foreach (var name in new[] { id + ".swf", id + ".ssf" })
            {
                var path = Path.Combine(characterFolder, name);
                if (File.Exists(path))
                    return path;
            }
            return Directory.GetFiles(characterFolder, "*.swf")
                .Concat(Directory.GetFiles(characterFolder, "*.ssf"))
                .FirstOrDefault(p => !Path.GetFileName(p).Equals("assets.swf", StringComparison.OrdinalIgnoreCase)
                                     && !Path.GetFileName(p).StartsWith("assets_", StringComparison.OrdinalIgnoreCase));
        }

        public static string DisplayNameForFolder(string characterFolder)
        {
            foreach (var file in new[] { ExpansionInfo.FileName, "css_meta.json" })
            {
                var path = Path.Combine(characterFolder, file);
                if (!File.Exists(path))
                    continue;
                try
                {
                    var doc = JObject.Parse(File.ReadAllText(path));
                    var name = (doc["displayName"] ?? doc["name"])?.ToString();
                    if (!string.IsNullOrWhiteSpace(name))
                        return name.Trim();
                }
                catch { /* next */ }
            }
            return Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        }

        public static IReadOnlyList<ExpansionAssetPackRow> ListPacks(string shellRoot)
        {
            var list = new List<ExpansionAssetPackRow>();
            var root = Path.Combine(shellRoot ?? "", "expansions", "character");
            if (!Directory.Exists(root))
                return list;
            foreach (var folder in Directory.GetDirectories(root).OrderBy(f => f, StringComparer.OrdinalIgnoreCase))
            {
                if (!File.Exists(AssetsPath(folder)))
                    continue;
                var id = Path.GetFileName(folder);
                list.Add(new ExpansionAssetPackRow(id, DisplayNameForFolder(folder), folder));
            }
            return list;
        }

        /// <summary>Four human-labeled editor modes (alias of <see cref="ListSlots"/>).</summary>
        public static IReadOnlyList<ExpansionAssetSlot> ListEditorModes(string assetsSwfPath) =>
            ListSlots(assetsSwfPath);

        /// <summary>Four human-labeled editor modes present in assets.swf.</summary>
        public static IReadOnlyList<ExpansionAssetSlot> ListSlots(string assetsSwfPath)
        {
            if (string.IsNullOrWhiteSpace(assetsSwfPath) || !File.Exists(assetsSwfPath))
                return Array.Empty<ExpansionAssetSlot>();
            var names = new HashSet<string>(
                SwfPackage.SymbolClassNames(File.ReadAllBytes(assetsSwfPath)),
                StringComparer.OrdinalIgnoreCase);
            var slots = new List<ExpansionAssetSlot>();
            foreach (var (key, display, linkage) in EditorModes)
            {
                if (key == "portrait")
                {
                    if (SharedPaLinkages.Any(names.Contains) || names.Contains("cssp"))
                        slots.Add(new ExpansionAssetSlot(key, display, "cssp"));
                    continue;
                }
                if (names.Contains(linkage))
                    slots.Add(new ExpansionAssetSlot(key, display, linkage));
            }
            return slots;
        }

        /// <summary>Linkages in assets.swf to replace for a wizard slot key.</summary>
        public static IReadOnlyList<string> LinkagesForSlot(string slotKey)
        {
            if (string.IsNullOrWhiteSpace(slotKey))
                return Array.Empty<string>();
            if (slotKey.Equals("pa", StringComparison.OrdinalIgnoreCase)
                || slotKey.Equals("portrait", StringComparison.OrdinalIgnoreCase))
                return SharedPaLinkages;
            var known = KnownSlots.FirstOrDefault(s => s.Key.Equals(slotKey, StringComparison.OrdinalIgnoreCase));
            if (!string.IsNullOrEmpty(known.Linkage))
                return new[] { known.Linkage };
            return new[] { slotKey.Trim() };
        }

        /// <summary>Primary linkage used for placeholder export.</summary>
        public static string PrimaryLinkageForSlot(string slotKey)
        {
            var list = LinkagesForSlot(slotKey);
            if (list.Count == 0)
                return slotKey;
            if (slotKey.Equals("pa", StringComparison.OrdinalIgnoreCase)
                || slotKey.Equals("portrait", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var prefer in new[] { "cssp", "classic", "allstar", "charselect" })
                {
                    if (list.Any(l => l.Equals(prefer, StringComparison.OrdinalIgnoreCase)))
                        return prefer;
                }
            }
            return list[0];
        }

        public static IReadOnlyList<FighterBitmapRow> ListFighterBitmaps(string fighterSwfPath)
        {
            if (string.IsNullOrWhiteSpace(fighterSwfPath) || !File.Exists(fighterSwfPath))
                return Array.Empty<FighterBitmapRow>();
            var bytes = File.ReadAllBytes(fighterSwfPath);
            return ListFighterBitmaps(bytes);
        }

        public static IReadOnlyList<FighterBitmapRow> ListFighterBitmaps(byte[] fighterSwfBytes)
        {
            return StageAssetSwap.List(fighterSwfBytes ?? Array.Empty<byte>())
                .Select(t => new FighterBitmapRow(t.CharacterId, t.Width, t.Height, t.Bgra))
                .Where(r => r.Width > 0 && r.Height > 0)
                .OrderByDescending(r => r.Area)
                .ThenBy(r => r.CharacterId)
                .ToList();
        }

        public static void WriteBgraPng(string path, byte[] bgra, int width, int height)
        {
            if (bgra == null || width < 1 || height < 1 || bgra.Length < width * height * 4)
                throw new ArgumentException("BGRA buffer does not match size.");
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var source = BitmapSource.Create(
                width, height, 96, 96, PixelFormats.Bgra32, null, bgra, width * 4);
            source.Freeze();
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(source));
            using var stream = File.Create(path);
            encoder.Save(stream);
        }

        public static Task<string?> ExportSlotPngAsync(
            string assetsSwfPath,
            string slotKey,
            string outputPngPath,
            CancellationToken cancellationToken = default)
        {
            var linkage = PrimaryLinkageForSlot(slotKey);
            return ExportLinkagePngAsync(assetsSwfPath, linkage, outputPngPath, cancellationToken);
        }

        public static async Task<string?> ExportLinkagePngAsync(
            string swfPath,
            string linkage,
            string outputPngPath,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return null;
            if (string.IsNullOrWhiteSpace(linkage))
                return null;
            var jpexs = new JpexsCliService();
            if (jpexs.ResolveExecutableOrBundled("") == null)
                return null;

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-exp-asset-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var menu = new MenuSlotService(jpexs);
                var map = await menu.ExportLinkageMapAsync(swfPath, null, cancellationToken)
                    .ConfigureAwait(false);
                if (!map.TryGetValue(linkage, out var spriteId))
                {
                    var hit = map.Keys.FirstOrDefault(k =>
                        k.Equals(linkage, StringComparison.OrdinalIgnoreCase)
                        || k.EndsWith("_" + linkage, StringComparison.OrdinalIgnoreCase)
                        || k.EndsWith("." + linkage, StringComparison.OrdinalIgnoreCase));
                    if (hit == null || !map.TryGetValue(hit, out spriteId))
                        return null;
                }

                var spriteDir = Path.Combine(work, "sprite");
                Directory.CreateDirectory(spriteDir);
                await jpexs.RunFfdecAsync(
                        "",
                        $"-selectid {spriteId} -format sprite:png -export sprite \"{spriteDir}\" \"{swfPath}\"",
                        cancellationToken,
                        TimeSpan.FromSeconds(45))
                    .ConfigureAwait(false);

                var png = Directory.GetFiles(spriteDir, "*.png", SearchOption.AllDirectories)
                    .OrderByDescending(f => new FileInfo(f).Length)
                    .FirstOrDefault();
                if (png == null || !File.Exists(png))
                    return null;

                Directory.CreateDirectory(Path.GetDirectoryName(outputPngPath)!);
                File.Copy(png, outputPngPath, overwrite: true);
                CharacterSelectPreviewService.TrimTransparentPadding(outputPngPath);
                return outputPngPath;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return null;
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        public static async Task ApplySlotAsync(
            string assetsSwfPath,
            string slotKey,
            string pngPath,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            string? portraitLinkageOverride = null)
        {
            if (string.IsNullOrWhiteSpace(assetsSwfPath) || !File.Exists(assetsSwfPath))
                throw new FileNotFoundException("assets.swf not found.", assetsSwfPath);
            if (string.IsNullOrWhiteSpace(pngPath) || !File.Exists(pngPath))
                throw new FileNotFoundException("Art PNG not found.", pngPath);

            var names = new HashSet<string>(
                SwfPackage.SymbolClassNames(File.ReadAllBytes(assetsSwfPath)),
                StringComparer.OrdinalIgnoreCase);
            List<string> linkages;
            if (slotKey.Equals("portrait", StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(portraitLinkageOverride))
            {
                var one = portraitLinkageOverride.Trim();
                linkages = names.Contains(one)
                    ? new List<string> { one }
                    : new List<string>();
                // cssp / shared PA: fan out when applying the shared portrait root.
                if (one.Equals("cssp", StringComparison.OrdinalIgnoreCase))
                {
                    linkages = SharedPaLinkages
                        .Where(names.Contains)
                        .Distinct(StringComparer.OrdinalIgnoreCase)
                        .ToList();
                }
            }
            else
            {
                linkages = LinkagesForSlot(slotKey)
                    .Where(names.Contains)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            if (linkages.Count == 0)
                throw new InvalidOperationException("No matching linkage in assets.swf for slot " + slotKey + ".");

            var pairs = linkages.Select(l => (l, pngPath)).ToList();
            progress?.Report("Replacing " + linkages.Count + " linkage(s) in assets.swf…");
            // Select portrait (bits 12) is a full replace — blue plate is shape/bits 8 underneath.
            await InjectPngsViaBitmapSwapAsync(
                    assetsSwfPath, pairs, progress, cancellationToken)
                .ConfigureAwait(false);

            // Invalidate Manage Mods select.png cache beside the pack.
            try
            {
                var folder = Path.GetDirectoryName(assetsSwfPath);
                if (!string.IsNullOrEmpty(folder))
                {
                    var preview = Path.Combine(folder, CharacterSelectPreviewService.PreviewFileName);
                    if (File.Exists(preview))
                        File.Delete(preview);
                }
            }
            catch { /* ignore */ }
        }

        /// <summary>
        /// Inject PNGs into expansion <c>assets.swf</c> by rewriting DefineBits tags in-place
        /// (<see cref="StageAssetSwap"/>). Avoids FFDec xml2swf.
        /// When <paramref name="preserveUnderlayWhereTransparent"/> is set for a linkage
        /// (CSS <c>select</c>), opaque pixels of the new art replace the target; transparent
        /// pixels keep the existing plate (blue background).
        /// </summary>
        public static async Task InjectPngsViaBitmapSwapAsync(
            string assetsSwfPath,
            IReadOnlyList<(string Linkage, string PngPath)> replacements,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            ISet<string>? preserveUnderlayWhereTransparent = null)
        {
            if (string.IsNullOrWhiteSpace(assetsSwfPath) || !File.Exists(assetsSwfPath))
                throw new FileNotFoundException("assets.swf not found.", assetsSwfPath);
            if (replacements == null || replacements.Count == 0)
                return;

            var jpexs = new JpexsCliService();
            if (jpexs.ResolveExecutableOrBundled("") == null)
                throw new InvalidOperationException("JPEXS was not found. Download Next2Flash from Setup.");

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-exp-swap-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var menu = new MenuSlotService(jpexs);
                progress?.Report("Mapping linkages in " + Path.GetFileName(assetsSwfPath) + "…");
                var map = await menu.ExportLinkageMapAsync(assetsSwfPath, null, cancellationToken)
                    .ConfigureAwait(false);
                var xmlPath = Path.Combine(work, "assets.xml");
                await jpexs.SwfToXmlAsync("", assetsSwfPath, xmlPath, cancellationToken)
                    .ConfigureAwait(false);
                var xml = await File.ReadAllTextAsync(xmlPath, cancellationToken).ConfigureAwait(false);

                var bytes = File.ReadAllBytes(assetsSwfPath);
                var tags = StageAssetSwap.List(bytes)
                    .ToDictionary(t => t.CharacterId);
                var swap = new Dictionary<int, StageImageTag>();

                foreach (var (linkage, png) in replacements)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (string.IsNullOrWhiteSpace(png) || !File.Exists(png))
                        throw new FileNotFoundException("Art PNG not found.", png);
                    if (!map.TryGetValue(linkage, out var spriteId))
                    {
                        progress?.Report("Skip " + linkage + " — linkage missing.");
                        continue;
                    }
                    var bitsId = MenuSlotService.FindLargestNestedBitsIdInXml(xml, spriteId);
                    if (bitsId == null && MenuSlotService.IsDefineBitsInXml(xml, spriteId))
                        bitsId = spriteId;
                    if (bitsId == null)
                    {
                        progress?.Report("Skip " + linkage + " — no nested bitmap.");
                        continue;
                    }
                    if (!tags.TryGetValue(bitsId.Value, out var tag) || tag.Width < 1 || tag.Height < 1)
                    {
                        progress?.Report("Skip " + linkage + " — bitmap " + bitsId + " unreadable.");
                        continue;
                    }
                    var bgra = LoadPngAsBgraFitted(png, tag.Width, tag.Height);
                    if (bgra == null)
                    {
                        progress?.Report("Skip " + linkage + " — could not decode PNG.");
                        continue;
                    }
                    var keepUnderlay = preserveUnderlayWhereTransparent != null
                        && preserveUnderlayWhereTransparent.Contains(linkage);
                    if (keepUnderlay && tag.Bgra != null && tag.Bgra.Length >= bgra.Length)
                    {
                        bgra = CompositeKeepUnderlay(tag.Bgra, bgra);
                        progress?.Report(
                            "Bitmap " + bitsId + " ← " + linkage + " (" + tag.Width + "×" + tag.Height
                            + ", keep plate).");
                    }
                    else
                    {
                        progress?.Report(
                            "Bitmap " + bitsId + " ← " + linkage + " (" + tag.Width + "×" + tag.Height + ").");
                    }
                    swap[bitsId.Value] = new StageImageTag(bitsId.Value, tag.Width, tag.Height, bgra);
                }

                if (swap.Count == 0)
                    throw new InvalidOperationException("No bitmaps could be resolved for art inject.");

                CommitBitmapSwap(assetsSwfPath, bytes, swap, progress);
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        /// <summary>Rewrite specific DefineBits character ids (cssp PA / charselect shadow).</summary>
        public static void InjectCharacterBitmaps(
            string assetsSwfPath,
            IReadOnlyDictionary<int, StageImageTag> replacements,
            IProgress<string>? progress = null)
        {
            if (string.IsNullOrWhiteSpace(assetsSwfPath) || !File.Exists(assetsSwfPath))
                throw new FileNotFoundException("assets.swf not found.", assetsSwfPath);
            if (replacements == null || replacements.Count == 0)
                return;
            var bytes = File.ReadAllBytes(assetsSwfPath);
            CommitBitmapSwap(assetsSwfPath, bytes, replacements, progress);
        }

        private static void CommitBitmapSwap(
            string assetsSwfPath,
            byte[] bytes,
            IReadOnlyDictionary<int, StageImageTag> swap,
            IProgress<string>? progress)
        {
            var next = StageAssetSwap.Swap(bytes, swap);
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-exp-swap-out-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var outPath = Path.Combine(work, "injected.swf");
                File.WriteAllBytes(outPath, next);
                MenuSlotService.CommitReplacedSwf(assetsSwfPath, outPath, "StageAssetSwap inject");
                progress?.Report("Injected " + swap.Count + " bitmap(s) into " + Path.GetFileName(assetsSwfPath) + ".");
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        /// <summary>
        /// Head PA bitmap id: prefer PlaceObject depth 7, then depth 4, then largest under the head sprite.
        /// Amy: <c>Amy_head</c> → bits 1572.
        /// </summary>
        public static int? FindHeadPaBitsId(string fighterXml, int headSpriteId)
        {
            foreach (var preferDepth in new[] { 7, 4 })
            {
                var id = MenuSlotService.FindPlacedBitsIdAtDepth(fighterXml, headSpriteId, preferDepth);
                if (id != null) return id;
            }
            return MenuSlotService.FindLargestNestedBitsIdInXml(fighterXml, headSpriteId);
        }

        /// <summary>Black silhouette of <paramref name="src"/> with reduced alpha (PA drop-shadow).</summary>
        public static byte[] MakeShadowBgra(byte[] srcBgra, int width, int height, double alphaScale = 0.65)
        {
            if (srcBgra == null || width < 1 || height < 1)
                throw new ArgumentException("Invalid shadow source.");
            var scale = Math.Clamp(alphaScale, 0.05, 1.0);
            var dest = new byte[width * height * 4];
            for (var i = 0; i < width * height; i++)
            {
                var o = i * 4;
                var a = srcBgra[o + 3];
                if (a < 16)
                    continue;
                dest[o] = 0;
                dest[o + 1] = 0;
                dest[o + 2] = 0;
                dest[o + 3] = (byte)Math.Clamp((int)Math.Round(a * scale), 0, 255);
            }
            return dest;
        }

        /// <summary>Where src alpha is opaque, use src; else keep underlay (blue CSS plate).</summary>
        public static byte[] CompositeKeepUnderlay(byte[] underlayBgra, byte[] overlayBgra)
        {
            var n = Math.Min(underlayBgra.Length, overlayBgra.Length);
            var dest = new byte[n];
            Buffer.BlockCopy(underlayBgra, 0, dest, 0, n);
            for (var i = 0; i + 3 < n; i += 4)
            {
                if (overlayBgra[i + 3] < 16)
                    continue;
                dest[i] = overlayBgra[i];
                dest[i + 1] = overlayBgra[i + 1];
                dest[i + 2] = overlayBgra[i + 2];
                dest[i + 3] = overlayBgra[i + 3];
            }
            return dest;
        }

        public static byte[]? LoadPngAsBgraFitted(string pngPath, int width, int height) =>
            LoadPngAsBgraContain(pngPath, width, height);

        /// <summary>
        /// Scale PNG into <paramref name="width"/>×<paramref name="height"/> preserving aspect
        /// (letterbox with transparent padding). Avoids stretch blur from non-uniform scale.
        /// </summary>
        public static byte[]? LoadPngAsBgraContain(string pngPath, int width, int height)
        {
            try
            {
                using var stream = File.OpenRead(pngPath);
                var decoder = BitmapDecoder.Create(
                    stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count == 0)
                    return null;
                var frame = decoder.Frames[0];
                return ContainScaleToBgra(frame, width, height);
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Fit <paramref name="srcBgra"/> into target size, aspect preserved, transparent pad.</summary>
        public static byte[] FitBgra(byte[] srcBgra, int srcW, int srcH, int destW, int destH)
        {
            if (srcW == destW && srcH == destH && srcBgra.Length >= destW * destH * 4)
                return srcBgra;
            // Prefer CPU path — WPF TransformedBitmap deadlocks / hangs off an STA thread (bootstrap).
            return FitBgraCpu(srcBgra, srcW, srcH, destW, destH);
        }

        /// <summary>
        /// Crop transparent margins from BGRA (same idea as JPEXS head PNG + TrimTransparentPadding).
        /// Returns the original buffer when padding is already tight.
        /// </summary>
        public static (byte[] Bgra, int Width, int Height) TrimTransparentBgra(
            byte[] bgra, int width, int height, byte alphaThreshold = 12)
        {
            if (bgra == null || width < 2 || height < 2 || bgra.Length < width * height * 4)
                return (bgra ?? Array.Empty<byte>(), width, height);
            var minX = width;
            var minY = height;
            var maxX = -1;
            var maxY = -1;
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (bgra[(y * width + x) * 4 + 3] <= alphaThreshold)
                        continue;
                    if (x < minX) minX = x;
                    if (y < minY) minY = y;
                    if (x > maxX) maxX = x;
                    if (y > maxY) maxY = y;
                }
            }
            if (maxX < minX || maxY < minY)
                return (bgra, width, height);
            var padL = minX;
            var padT = minY;
            var padR = width - 1 - maxX;
            var padB = height - 1 - maxY;
            var maxPad = Math.Max(Math.Max(padL, padR), Math.Max(padT, padB));
            if (maxPad <= Math.Max(2, Math.Min(width, height) / 12))
                return (bgra, width, height);
            var cw = maxX - minX + 1;
            var ch = maxY - minY + 1;
            var next = new byte[cw * ch * 4];
            for (var y = 0; y < ch; y++)
            {
                Buffer.BlockCopy(
                    bgra, ((minY + y) * width + minX) * 4,
                    next, y * cw * 4,
                    cw * 4);
            }
            return (next, cw, ch);
        }

        /// <summary>Nearest-neighbor contain-fit with transparent letterbox (no WPF).</summary>
        public static byte[] FitBgraCpu(byte[] srcBgra, int srcW, int srcH, int destW, int destH)
        {
            if (srcW < 1 || srcH < 1 || destW < 1 || destH < 1)
                throw new ArgumentException("Invalid FitBgraCpu size.");
            if (srcW == destW && srcH == destH && srcBgra.Length >= destW * destH * 4)
                return srcBgra;
            var scale = Math.Min((double)destW / srcW, (double)destH / srcH);
            var drawW = Math.Max(1, (int)Math.Round(srcW * scale));
            var drawH = Math.Max(1, (int)Math.Round(srcH * scale));
            var ox = (destW - drawW) / 2;
            var oy = (destH - drawH) / 2;
            var dest = new byte[destW * destH * 4];
            for (var y = 0; y < drawH; y++)
            {
                var sy = Math.Min(srcH - 1, (int)(y / scale));
                for (var x = 0; x < drawW; x++)
                {
                    var sx = Math.Min(srcW - 1, (int)(x / scale));
                    var si = (sy * srcW + sx) * 4;
                    var di = ((oy + y) * destW + (ox + x)) * 4;
                    dest[di] = srcBgra[si];
                    dest[di + 1] = srcBgra[si + 1];
                    dest[di + 2] = srcBgra[si + 2];
                    dest[di + 3] = srcBgra[si + 3];
                }
            }
            return dest;
        }

        /// <summary>
        /// Nearest-neighbor stretch to fill the dest (no letterbox). Used for the CSS blue plate tile.
        /// </summary>
        public static byte[] StretchBgraCpu(byte[] srcBgra, int srcW, int srcH, int destW, int destH)
        {
            if (srcW < 1 || srcH < 1 || destW < 1 || destH < 1)
                throw new ArgumentException("Invalid StretchBgraCpu size.");
            if (srcW == destW && srcH == destH && srcBgra.Length >= destW * destH * 4)
                return srcBgra;
            var dest = new byte[destW * destH * 4];
            for (var y = 0; y < destH; y++)
            {
                var sy = Math.Min(srcH - 1, (int)(y * (double)srcH / destH));
                for (var x = 0; x < destW; x++)
                {
                    var sx = Math.Min(srcW - 1, (int)(x * (double)srcW / destW));
                    var si = (sy * srcW + sx) * 4;
                    var di = (y * destW + x) * 4;
                    dest[di] = srcBgra[si];
                    dest[di + 1] = srcBgra[si + 1];
                    dest[di + 2] = srcBgra[si + 2];
                    dest[di + 3] = srcBgra[si + 3];
                }
            }
            return dest;
        }

        private static byte[]? ContainScaleToBgra(BitmapSource frame, int destW, int destH)
        {
            if (destW < 1 || destH < 1)
                return null;
            var srcW = Math.Max(1, frame.PixelWidth);
            var srcH = Math.Max(1, frame.PixelHeight);
            var scale = Math.Min((double)destW / srcW, (double)destH / srcH);
            var drawW = Math.Max(1, (int)Math.Round(srcW * scale));
            var drawH = Math.Max(1, (int)Math.Round(srcH * scale));
            var ox = (destW - drawW) / 2;
            var oy = (destH - drawH) / 2;

            var scaled = new TransformedBitmap(frame, new ScaleTransform(scale, scale));
            RenderOptions.SetBitmapScalingMode(scaled, BitmapScalingMode.HighQuality);
            var converted = new FormatConvertedBitmap(scaled, PixelFormats.Bgra32, null, 0);
            converted.Freeze();

            var dest = new WriteableBitmap(destW, destH, 96, 96, PixelFormats.Bgra32, null);
            dest.Lock();
            try
            {
                // Clear to transparent.
                var clear = new byte[destW * destH * 4];
                dest.WritePixels(new System.Windows.Int32Rect(0, 0, destW, destH), clear, destW * 4, 0);
                var piece = new byte[drawW * drawH * 4];
                converted.CopyPixels(new System.Windows.Int32Rect(0, 0, drawW, drawH), piece, drawW * 4, 0);
                dest.WritePixels(new System.Windows.Int32Rect(ox, oy, drawW, drawH), piece, drawW * 4, 0);
                var bgra = new byte[destW * destH * 4];
                dest.CopyPixels(bgra, destW * 4, 0);
                return bgra;
            }
            finally
            {
                dest.Unlock();
            }
        }

        /// <summary>Series icon names from mappings.json plus common smash fallbacks.</summary>
        public static IReadOnlyList<string> ListSeriesIconChoices(string? installRoot, string? prefer = null)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Add(string? s)
            {
                if (!string.IsNullOrWhiteSpace(s))
                    set.Add(s.Trim());
            }
            Add("smash_symbol");
            Add(prefer);
            try
            {
                var root = installRoot;
                if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                    root = ShellWorkspaceService.FindBuildFolder();
                if (!string.IsNullOrWhiteSpace(root))
                {
                    var mapPath = Path.Combine(root, "data", "misc", "mappings.json");
                    if (File.Exists(mapPath))
                    {
                        var doc = JObject.Parse(File.ReadAllText(mapPath));
                        foreach (var icon in MappingsEditService.ListSeriesIcons(doc))
                            Add(icon);
                    }
                }
            }
            catch { /* ignore */ }

            return set.OrderBy(s => s, StringComparer.OrdinalIgnoreCase).ToList();
        }

        /// <summary>Donor template chids in expansion <c>assets.swf</c> (Buu ui_tpl).</summary>
        public const int TemplateSelectBitsId = 12;
        public const int TemplateCsspBitsId = 3;
        public const int TemplateCharselectBitsId = 26;
        public const int TemplateIconShapeId = 17;

        /// <summary>
        /// Head PA bitmap id: prefer PlaceObject depth 7 then 4 when that place is bits;
        /// else largest bits reachable via nested sprites / shape bitmap fills (Amy → 1572).
        /// </summary>
        public static int? FindHeadPaBitsIdBinary(byte[] swfBytes, int headSpriteId)
        {
            if (!TryPlainSwf(swfBytes, out var swf))
                return null;
            var index = BuildCharacterIndex(swf);
            var found = new List<(int BitsId, int PlaceDepth, int Pixels)>();
            CollectBitsUnderCharacter(swf, index, headSpriteId, placeDepth: 0, nest: 0, found, new HashSet<int>());
            if (found.Count == 0)
                return null;
            foreach (var prefer in new[] { 7, 4 })
            {
                var hit = found.FirstOrDefault(f => f.PlaceDepth == prefer);
                if (hit.BitsId != 0)
                    return hit.BitsId;
            }
            return found.OrderByDescending(f => f.Pixels).First().BitsId;
        }

        /// <summary>
        /// Largest DefineBits under a character (bits / nested sprite / shape fill).
        /// When the export is vector-only, returns null — caller may rasterize via StageBackdrop.
        /// </summary>
        public static StageImageTag? FindLargestBitsUnder(byte[] swfBytes, int characterId)
        {
            if (!TryPlainSwf(swfBytes, out var swf))
                return null;
            var direct = StageAssetSwap.Find(swfBytes, characterId);
            if (direct?.Bgra != null)
                return direct;
            var index = BuildCharacterIndex(swf);
            var found = new List<(int BitsId, int PlaceDepth, int Pixels)>();
            CollectBitsUnderCharacter(swf, index, characterId, placeDepth: 0, nest: 0, found, new HashSet<int>());
            if (found.Count == 0)
                return null;
            var bestId = found.OrderByDescending(f => f.Pixels).First().BitsId;
            return StageAssetSwap.Find(swfBytes, bestId);
        }

        /// <summary>DefineText / DefineEditText character ids placed inside a DefineSprite.</summary>
        public static List<int> FindTextIdsInSprite(byte[] swfBytes, int spriteId)
        {
            var textIds = CollectCharacterIdsByTagCodes(swfBytes, new HashSet<int> { 11, 33, 37 });
            var hits = new List<int>();
            foreach (var p in ListSpriteCharacterPlacements(swfBytes, spriteId))
            {
                if (textIds.Contains(p.CharacterId) && !hits.Contains(p.CharacterId))
                    hits.Add(p.CharacterId);
            }
            return hits;
        }

        public static List<(int Depth, int CharacterId)> ListSpriteCharacterPlacements(
            byte[] swfBytes, int spriteId)
        {
            var list = new List<(int Depth, int CharacterId)>();
            if (!TryPlainSwf(swfBytes, out var swf))
                return list;
            if (!TryFindDefineSpriteBody(swf, spriteId, out var bodyStart, out var bodyLen))
                return list;
            var end = bodyStart + bodyLen;
            // DefineSprite body: spriteId UI16 + frameCount UI16 + tags…
            var pos = bodyStart + 4;
            while (pos + 2 <= end)
            {
                var codeLen = swf[pos] | (swf[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > end) break;
                    len = swf[pos + 2] | (swf[pos + 3] << 8) | (swf[pos + 4] << 16) | (swf[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0)
                    break;
                if (len < 0 || pos + head + len > end)
                    break;
                var tagPos = pos + head;
                if ((code == 4 || code == 26 || code == 70)
                    && TryReadPlaceCharacter(swf, tagPos, len, code, out var depth, out var cid))
                {
                    list.Add((depth, cid));
                }
                pos += head + len;
            }
            return list;
        }

        private static HashSet<int> CollectCharacterIdsByTagCodes(byte[] swfBytes, HashSet<int> codes)
        {
            var ids = new HashSet<int>();
            if (!TryPlainSwf(swfBytes, out var swf))
                return ids;
            var pos = HeaderLength(swf);
            while (pos + 2 <= swf.Length)
            {
                var codeLen = swf[pos] | (swf[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > swf.Length) break;
                    len = swf[pos + 2] | (swf[pos + 3] << 8) | (swf[pos + 4] << 16) | (swf[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0) break;
                if (len < 0 || pos + head + len > swf.Length) break;
                if (codes.Contains(code) && len >= 2)
                {
                    var id = swf[pos + head] | (swf[pos + head + 1] << 8);
                    ids.Add(id);
                }
                pos += head + len;
            }
            return ids;
        }

        private sealed class CharacterIndex
        {
            public Dictionary<int, (int Code, int Pos, int Len)> Tags { get; } = new();
            public HashSet<int> BitsIds { get; } = new();
            public HashSet<int> SpriteIds { get; } = new();
            public HashSet<int> ShapeIds { get; } = new();
        }

        private static CharacterIndex BuildCharacterIndex(byte[] swf)
        {
            var index = new CharacterIndex();
            var pos = HeaderLength(swf);
            while (pos + 2 <= swf.Length)
            {
                var codeLen = swf[pos] | (swf[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > swf.Length) break;
                    len = swf[pos + 2] | (swf[pos + 3] << 8) | (swf[pos + 4] << 16) | (swf[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0) break;
                if (len < 0 || pos + head + len > swf.Length) break;
                if (len >= 2)
                {
                    var id = swf[pos + head] | (swf[pos + head + 1] << 8);
                    index.Tags[id] = (code, pos + head, len);
                    if (code is 20 or 36 or 6 or 21 or 35)
                        index.BitsIds.Add(id);
                    else if (code == 39)
                        index.SpriteIds.Add(id);
                    else if (code is 2 or 22 or 32 or 83)
                        index.ShapeIds.Add(id);
                }
                pos += head + len;
            }
            return index;
        }

        private static void CollectBitsUnderCharacter(
            byte[] swf,
            CharacterIndex index,
            int characterId,
            int placeDepth,
            int nest,
            List<(int BitsId, int PlaceDepth, int Pixels)> found,
            HashSet<int> stack)
        {
            if (nest > 6 || !stack.Add(characterId))
                return;
            if (index.BitsIds.Contains(characterId))
            {
                var tag = StageAssetSwap.Find(swf, characterId);
                if (tag?.Bgra != null)
                    found.Add((characterId, placeDepth, tag.Width * tag.Height));
                return;
            }
            if (index.ShapeIds.Contains(characterId)
                && index.Tags.TryGetValue(characterId, out var shape))
            {
                foreach (var bid in ReadShapeBitmapIds(swf, shape.Pos, shape.Len, shape.Code))
                {
                    if (!index.BitsIds.Contains(bid)) continue;
                    var tag = StageAssetSwap.Find(swf, bid);
                    if (tag?.Bgra == null) continue;
                    found.Add((bid, placeDepth, tag.Width * tag.Height));
                }
                return;
            }
            if (index.SpriteIds.Contains(characterId))
            {
                foreach (var p in ListSpriteCharacterPlacements(swf, characterId))
                    CollectBitsUnderCharacter(
                        swf, index, p.CharacterId, p.Depth, nest + 1, found, stack);
            }
        }

        /// <summary>Bitmap fill character ids from a DefineShape* tag body.</summary>
        private static List<int> ReadShapeBitmapIds(byte[] swf, int bodyPos, int bodyLen, int code)
        {
            var ids = new List<int>();
            try
            {
                // body: shapeId UI16 + bounds RECT [+ edgeBounds + flags for Shape4] + ShapeWithStyle
                var br = new BitReader(swf, bodyPos + 2, bodyPos + bodyLen);
                if (!br.ReadRect()) return ids;
                if (code == 83)
                {
                    if (!br.ReadRect()) return ids; // edgeBounds
                    br.Align();
                    if (!br.Has(1)) return ids;
                    br.U8(); // flags
                }
                br.Align();
                var fillCount = br.U8();
                if (fillCount == 0xFF)
                    fillCount = br.U16();
                for (var i = 0; i < fillCount && br.Has(1); i++)
                {
                    var type = br.U8();
                    if (type is 0x00)
                    {
                        // solid RGB or RGBA
                        br.Skip(code is 32 or 83 ? 4 : 3);
                    }
                    else if (type is 0x10 or 0x12 or 0x13)
                    {
                        // gradient
                        if (!br.ReadMatrix()) break;
                        br.Align();
                        var spread = br.U8();
                        var count = spread & 0x0F;
                        var gradRgb = code is 32 or 83 ? 5 : 4; // ratio + RGB/RGBA
                        br.Skip(count * gradRgb);
                    }
                    else if (type is 0x40 or 0x41 or 0x42 or 0x43)
                    {
                        var bid = br.U16();
                        if (bid != 0 && bid != 65535 && !ids.Contains(bid))
                            ids.Add(bid);
                        if (!br.ReadMatrix()) break;
                        br.Align();
                    }
                    else
                    {
                        // Unknown fill — stop rather than desync.
                        break;
                    }
                }
            }
            catch
            {
                // leave whatever we collected
            }
            return ids;
        }

        private sealed class BitReader
        {
            private readonly byte[] _data;
            private readonly int _end;
            private int _i;
            private int _n;
            private int _b;

            public BitReader(byte[] data, int start, int end)
            {
                _data = data;
                _i = start;
                _end = end;
            }

            public bool Has(int bytes) => _i + bytes <= _end;

            public void Align() => _n = 0;

            public int U8()
            {
                Align();
                return _i < _end ? _data[_i++] : 0;
            }

            public int U16()
            {
                Align();
                if (_i + 1 >= _end) return 0;
                var v = _data[_i] | (_data[_i + 1] << 8);
                _i += 2;
                return v;
            }

            public void Skip(int n)
            {
                Align();
                _i = Math.Min(_end, _i + n);
            }

            public bool ReadRect()
            {
                if (_i >= _end) return false;
                var nbits = Ub(5);
                Sb(nbits); Sb(nbits); Sb(nbits); Sb(nbits);
                Align();
                return true;
            }

            public bool ReadMatrix()
            {
                Align();
                if (_i >= _end) return false;
                if (Ub(1) != 0)
                {
                    var n = Ub(5);
                    Sb(n); Sb(n);
                }
                if (Ub(1) != 0)
                {
                    var n = Ub(5);
                    Sb(n); Sb(n);
                }
                var nTranslate = Ub(5);
                Sb(nTranslate); Sb(nTranslate);
                Align();
                return true;
            }

            private int Ub(int n)
            {
                var v = 0;
                for (var k = 0; k < n; k++)
                {
                    if (_n == 0)
                    {
                        if (_i >= _end) return v;
                        _b = _data[_i++];
                        _n = 8;
                    }
                    _n--;
                    v = (v << 1) | ((_b >> _n) & 1);
                }
                return v;
            }

            private int Sb(int n)
            {
                var v = Ub(n);
                if (n > 0 && (v & (1 << (n - 1))) != 0)
                    v -= 1 << n;
                return v;
            }
        }

        private static bool TryPlainSwf(byte[]? raw, out byte[] swf)
        {
            swf = Array.Empty<byte>();
            if (raw == null || raw.Length < 8) return false;
            try { swf = SwfPackage.ToSwf(raw); }
            catch { return false; }
            return swf.Length >= 8 && swf[0] == (byte)'F';
        }

        private static int HeaderLength(byte[] swf)
        {
            var rect = swf.Length > 8 ? (swf[8] >> 3) : 0;
            return 8 + (5 + rect * 4 + 7) / 8 + 4;
        }

        private static bool TryFindDefineSpriteBody(
            byte[] swf, int spriteId, out int bodyStart, out int bodyLen)
        {
            bodyStart = 0;
            bodyLen = 0;
            var pos = HeaderLength(swf);
            while (pos + 2 <= swf.Length)
            {
                var codeLen = swf[pos] | (swf[pos + 1] << 8);
                var code = codeLen >> 6;
                var len = codeLen & 0x3F;
                var head = 2;
                if (len == 0x3F)
                {
                    if (pos + 6 > swf.Length) return false;
                    len = swf[pos + 2] | (swf[pos + 3] << 8) | (swf[pos + 4] << 16) | (swf[pos + 5] << 24);
                    head = 6;
                }
                if (code == 0) return false;
                if (len < 0 || pos + head + len > swf.Length) return false;
                if (code == 39 && len >= 4)
                {
                    var id = swf[pos + head] | (swf[pos + head + 1] << 8);
                    if (id == spriteId)
                    {
                        bodyStart = pos + head;
                        bodyLen = len;
                        return true;
                    }
                }
                pos += head + len;
            }
            return false;
        }

        private static bool TryReadPlaceCharacter(
            byte[] swf, int pos, int len, int code, out int depth, out int characterId)
        {
            depth = 0;
            characterId = 0;
            if (code == 4)
            {
                if (len < 4) return false;
                characterId = swf[pos] | (swf[pos + 1] << 8);
                depth = swf[pos + 2] | (swf[pos + 3] << 8);
                return true;
            }
            if (len < 3) return false;
            var flags = swf[pos];
            var q = 1;
            if (code == 70)
            {
                if (len < 4) return false;
                q = 2;
            }
            depth = swf[pos + q] | (swf[pos + q + 1] << 8);
            q += 2;
            // PlaceObject3: optional className before characterId (HasClassName=0x02,
            // or HasImage=0x01 with HasCharacter). FilterList (0x10) is AFTER matrix — do not skip here.
            if (code == 70)
            {
                var flags2 = swf[pos + 1];
                var hasClassName = (flags2 & 0x02) != 0
                                   || ((flags2 & 0x01) != 0 && (flags & 0x02) != 0);
                if (hasClassName)
                {
                    while (q < len && swf[pos + q] != 0) q++;
                    q++;
                    if (q > len) return false;
                }
            }
            // HasCharacter = 0x02; characterId before matrix/name.
            if ((flags & 0x02) == 0 || q + 2 > len)
                return false;
            characterId = swf[pos + q] | (swf[pos + q + 1] << 8);
            return true;
        }

        public static void OpenInJpexs(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                throw new FileNotFoundException("SWF not found.", swfPath);
            var dir = AppPaths.FfdecDirectory;
            var jar = dir == null ? null : Path.Combine(dir, "ffdec.jar");
            var java = AppPaths.JreJavaExe;
            if (string.IsNullOrWhiteSpace(jar) || !File.Exists(jar) || string.IsNullOrWhiteSpace(java))
                throw new InvalidOperationException("JPEXS was not found. Download Next2Flash from Setup.");
            var javaw = Path.Combine(Path.GetDirectoryName(java)!, "javaw.exe");
            if (File.Exists(javaw))
                java = javaw;
            var psi = new System.Diagnostics.ProcessStartInfo
            {
                FileName = java,
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden,
            };
            psi.ArgumentList.Add("-jar");
            psi.ArgumentList.Add(jar);
            psi.ArgumentList.Add(swfPath);
            System.Diagnostics.Process.Start(psi);
        }
    }
}
