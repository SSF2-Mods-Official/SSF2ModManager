using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Writes <c>assets/*.png</c> from fighter art, then assembles pack <c>assets.swf</c>
    /// (bitmap inject + DefineText name scaled to bar bounds). Shell prefers that SWF for select.
    /// </summary>
    public static class ExpansionAssetsBootstrap
    {
        public const int TemplateSelectBitsId = 12;
        public const int TemplateCsspBitsId = 3;
        public const int TemplateCharselectBitsId = 26;
        public const int TemplateIconBitsId = 27; // prepared donor: icon sprite places bits 27

        public static async Task ApplyAsync(
            string characterFolder,
            string fighterSwfPath,
            string displayName,
            ExpansionArtIdentity? art = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default,
            bool applyBaseCostumeRecolor = true,
            string? costumeSourcePath = null)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return;
            if (string.IsNullOrWhiteSpace(fighterSwfPath) || !File.Exists(fighterSwfPath))
                return;

            var sw = Stopwatch.StartNew();
            art ??= ExpansionArtIdentityResolver.ResolveFile(fighterSwfPath);
            var shown = string.IsNullOrWhiteSpace(displayName)
                ? (art.DisplayName ?? art.LinkageId ?? Path.GetFileName(characterFolder) ?? "Character")
                : displayName.Trim();

            var assetsDir = Path.Combine(characterFolder, "assets");
            Directory.CreateDirectory(assetsDir);

            progress?.Report("Assets: write folder art…");
            var fighterBytes = File.ReadAllBytes(fighterSwfPath);
            var fMap = SwfPackage.SymbolClassMap(fighterBytes);

            // Chip art = donor select.png + PA bitmap + name text. Prefer PA for select_src.
            byte[]? selectBgra = null;
            var selectW = 0;
            var selectH = 0;
            StageImageTag? paTag = null;
            if (!string.IsNullOrWhiteSpace(art.HeadLinkage)
                && TryResolveSymbolId(fMap, art.HeadLinkage, out var headSid))
            {
                var paId = ExpansionAssetsEditor.FindHeadPaBitsIdBinary(fighterBytes, headSid);
                if (paId != null)
                {
                    paTag = StageAssetSwap.Find(fighterBytes, paId.Value);
                    if (paTag?.Bgra != null)
                        progress?.Report(
                            "Assets: PA bits " + paId + " (" + paTag.Width + "×" + paTag.Height + ").");
                }
            }

            var selectSrcPath = Path.Combine(assetsDir, CssSelectChipPng.SelectSrcFileName);
            // Portrait only — never pack-root select.png (that is already chrome → nested chips).
            if (paTag?.Bgra != null && !IsMostlyBlackOpaque(paTag.Bgra))
            {
                selectBgra = paTag.Bgra;
                selectW = paTag.Width;
                selectH = paTag.Height;
                progress?.Report("Assets: select_src ← PA.");
            }
            else if (!string.IsNullOrWhiteSpace(art.HeadLinkage))
            {
                var headPaint = StageBackdrop.ComposeSymbol(
                    fighterBytes, art.HeadLinkage, preferComposite: true);
                if (headPaint != null && headPaint.Value.Bgra != null
                    && !IsMostlyBlackOpaque(headPaint.Value.Bgra))
                {
                    var trimmed = ExpansionAssetsEditor.TrimTransparentBgra(
                        headPaint.Value.Bgra, headPaint.Value.Width, headPaint.Value.Height);
                    selectBgra = trimmed.Bgra;
                    selectW = trimmed.Width;
                    selectH = trimmed.Height;
                    progress?.Report("Assets: select_src ← " + art.HeadLinkage + " (no PA).");
                }
            }

            if (selectBgra != null && applyBaseCostumeRecolor)
            {
                var pairs = LoadPalettePairs(fighterBytes, costumeSourcePath);
                if (pairs.Count > 0)
                {
                    selectBgra = CostumePaletteRecolor.ApplyToBgra(selectBgra, pairs);
                    progress?.Report("Assets: recolored select_src (" + pairs.Count + " pairs).");
                }
            }

            if (selectBgra != null)
                ExpansionAssetsEditor.WriteBgraPng(selectSrcPath, selectBgra, selectW, selectH);

            // cssp must be colored art — black PA silhouettes bleed as huge shadows in the player box.
            byte[]? csspBgra = null;
            var csspW = 0;
            var csspH = 0;
            if (paTag?.Bgra != null && !IsMostlyBlackOpaque(paTag.Bgra))
            {
                csspBgra = paTag.Bgra;
                csspW = paTag.Width;
                csspH = paTag.Height;
            }
            else if (!string.IsNullOrWhiteSpace(art.HeadLinkage))
            {
                var csspPaint = StageBackdrop.ComposeSymbol(
                    fighterBytes, art.HeadLinkage, preferComposite: true);
                if (csspPaint != null && csspPaint.Value.Bgra != null
                    && !IsMostlyBlackOpaque(csspPaint.Value.Bgra))
                {
                    csspBgra = csspPaint.Value.Bgra;
                    csspW = csspPaint.Value.Width;
                    csspH = csspPaint.Value.Height;
                    progress?.Report(
                        "Assets: cssp ← compose " + art.HeadLinkage + " (PA was black silhouette).");
                }
            }
            if (csspBgra == null && selectBgra != null && !IsMostlyBlackOpaque(selectBgra))
            {
                csspBgra = selectBgra;
                csspW = selectW;
                csspH = selectH;
                progress?.Report("Assets: cssp ← select art (no colored PA).");
            }
            // Last resort: select_src portrait already on disk.
            if (csspBgra == null && File.Exists(selectSrcPath))
            {
                var loaded = LoadPngBgraCpu(selectSrcPath);
                if (loaded != null && !IsMostlyBlackOpaque(loaded.Value.Bgra))
                {
                    csspBgra = loaded.Value.Bgra;
                    csspW = loaded.Value.Width;
                    csspH = loaded.Value.Height;
                    progress?.Report("Assets: cssp ← assets/select_src.png.");
                }
            }

            if (csspBgra != null)
            {
                ExpansionAssetsEditor.WriteBgraPng(
                    Path.Combine(assetsDir, "cssp.png"), csspBgra, csspW, csspH);
                var shadowFit = ExpansionAssetsEditor.FitBgra(csspBgra, csspW, csspH, 134, 129);
                var shadow = ExpansionAssetsEditor.MakeShadowBgra(shadowFit, 134, 129, 0.65);
                ExpansionAssetsEditor.WriteBgraPng(
                    Path.Combine(assetsDir, "charselect.png"), shadow, 134, 129);
            }
            else
                progress?.Report("Assets: cssp skipped — no colored portrait art.");

            // --- icon.png (prefer css_meta.seriesIcon over SymbolClass guess) ---
            var seriesIcon = art.SeriesIcon;
            try
            {
                var meta = ExpansionInfo.Load(characterFolder);
                var metaIcon = meta["seriesIcon"]?.ToString();
                if (!string.IsNullOrWhiteSpace(metaIcon))
                    seriesIcon = metaIcon.Trim();
                else if (!string.IsNullOrWhiteSpace(art.SeriesIcon))
                    meta["seriesIcon"] = art.SeriesIcon;
                meta["name"] = shown;
                meta.Remove("displayName");
                ExpansionInfo.Save(characterFolder, meta);
                var legacy = Path.Combine(characterFolder, "css_meta.json");
                if (File.Exists(legacy))
                {
                    try { File.Delete(legacy); } catch { /* ignore */ }
                }
            }
            catch { /* ignore */ }

            if (!string.IsNullOrWhiteSpace(seriesIcon))
            {
                StageImageTag? iconTag = TryPaintIcon(fighterBytes, fMap, seriesIcon);
                var usedIcon = seriesIcon;
                // Meta may name a non-drawable export (e.g. DragonBallsign); fall back to art guess.
                if (iconTag?.Bgra == null
                    && !string.IsNullOrWhiteSpace(art.SeriesIcon)
                    && !string.Equals(art.SeriesIcon, seriesIcon, StringComparison.OrdinalIgnoreCase))
                {
                    iconTag = TryPaintIcon(fighterBytes, fMap, art.SeriesIcon);
                    if (iconTag?.Bgra != null)
                        usedIcon = art.SeriesIcon;
                }
                if (iconTag?.Bgra != null)
                {
                    ExpansionAssetsEditor.WriteBgraPng(
                        Path.Combine(assetsDir, "icon.png"),
                        iconTag.Bgra, iconTag.Width, iconTag.Height);
                    progress?.Report(
                        "Assets: icon ← " + usedIcon + " (" + iconTag.Width + "×" + iconTag.Height + ").");
                }
                else
                    progress?.Report("Assets: icon skipped — no drawable art for " + seriesIcon + ".");
            }

            // Display name lives on info.json — do not write assets/name.txt.
            try
            {
                var info = ExpansionInfo.Load(characterFolder);
                if (string.IsNullOrWhiteSpace(info["name"]?.ToString()))
                    info["name"] = shown;
                ExpansionInfo.Save(characterFolder, info);
            }
            catch { /* ignore */ }
            WriteAssetsJson(assetsDir);
            progress?.Report("Assets: info.json name = \"" + shown + "\".");
            // Folder slots that assets.swf used to own alone.
            var csspPath = Path.Combine(assetsDir, "cssp.png");
            if (File.Exists(csspPath))
            {
                foreach (var twin in new[] { "classic.png", "allstar.png" })
                {
                    var twinPath = Path.Combine(assetsDir, twin);
                    if (!File.Exists(twinPath) || new FileInfo(twinPath).Length <= 64)
                    {
                        File.Copy(csspPath, twinPath, overwrite: true);
                        progress?.Report("Assets: " + twin + " ← cssp.png.");
                    }
                }
            }

            cancellationToken.ThrowIfCancellationRequested();
            await AssembleFromFolderAsync(characterFolder, progress, cancellationToken)
                .ConfigureAwait(false);

            progress?.Report("Assets bootstrap done in " + sw.ElapsedMilliseconds + " ms.");
        }

        /// <summary>
        /// Injects folder PNGs into <c>assets.swf</c> and sets select/event DefineText
        /// (bounds + PlaceObject scale so the name fits the bar).
        /// </summary>
        public static bool AssembleFromFolder(string characterFolder, IProgress<string>? progress = null) =>
            AssembleFromFolderAsync(characterFolder, progress).GetAwaiter().GetResult();

        public static async Task<bool> AssembleFromFolderAsync(
            string characterFolder,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var assetsDir = Path.Combine(characterFolder, "assets");
            if (!Directory.Exists(assetsDir))
                return false;
            cancellationToken.ThrowIfCancellationRequested();

            var assetsSwf = Path.Combine(characterFolder, "assets.swf");
            try
            {
                if (!AssetsLooksIntact(assetsSwf))
                {
                    var donor = EnsurePreparedDonor(characterFolder, progress);
                    if (donor == null || !File.Exists(donor))
                    {
                        progress?.Report("Assets: assemble skipped — no donor assets.swf.");
                        return false;
                    }
                    File.Copy(donor, assetsSwf, overwrite: true);
                    progress?.Report("Assets: assets.swf ← prepared donor.");
                }

                var replacements = new List<(string Linkage, string PngPath)>();
                void AddIf(string linkage, string fileName)
                {
                    var p = Path.Combine(assetsDir, fileName);
                    if (File.Exists(p))
                        replacements.Add((linkage, p));
                }

                // select bits = portrait only; blue plate is a separate shape under it.
                AddIf("select", CssSelectChipPng.SelectSrcFileName);
                if (!replacements.Any(r => r.Linkage.Equals("select", StringComparison.OrdinalIgnoreCase)))
                    AddIf("select", CssSelectChipPng.SelectFileName);
                AddIf("cssp", "cssp.png");
                AddIf("classic", "cssp.png");
                AddIf("classic_trophy", "cssp.png");
                AddIf("allstar", "cssp.png");
                AddIf("charselect", "charselect.png");
                AddIf("icon", "icon.png");

                if (replacements.Count > 0)
                {
                    await ExpansionAssetsEditor.InjectPngsViaBitmapSwapAsync(
                            assetsSwf, replacements, progress, cancellationToken)
                        .ConfigureAwait(false);
                }

                var label = CssSelectChipPng.ResolveLabel(assetsDir);
                if (string.IsNullOrEmpty(label) || label == "???")
                    label = Path.GetFileName(characterFolder) ?? "???";

                var jpexs = new JpexsCliService();
                var menu = new MenuSlotService(jpexs);
                await menu.RewriteLinkageLabelsBatchAsync(
                        assetsSwf,
                        new[] { "select", "event" },
                        label,
                        jpexsPath: null,
                        progress,
                        cancellationToken,
                        scaleSelectLayout: true)
                    .ConfigureAwait(false);

                progress?.Report(
                    "Assets: assembled assets.swf label=\""
                    + MenuSlotService.BuildSingleLineChipLabel(label) + "\".");
                return AssetsLooksIntact(assetsSwf);
            }
            catch (Exception ex)
            {
                progress?.Report("Assets: assemble failed — " + ex.Message);
                return false;
            }
        }

        /// <summary>
        /// Buu donor with icon sprite retargeted to empty bits 27 (pixels-only swaps thereafter).
        /// </summary>
        public static string? EnsurePreparedDonor(
            string? characterFolder = null, IProgress<string>? progress = null)
        {
            var build = TryBuildRoot(characterFolder);
            if (build == null) return null;
            var donorDir = Path.Combine(build, "data", "ssf2mm", "expansions");
            var donorPath = Path.Combine(donorDir, "assets_donor.swf");
            if (File.Exists(donorPath) && AssetsLooksIntact(donorPath))
            {
                // Already prepared if icon sprite places bits 27.
                var places = ExpansionAssetsEditor.ListSpriteCharacterPlacements(
                    File.ReadAllBytes(donorPath), 18);
                if (places.Any(p => p.CharacterId == TemplateIconBitsId))
                    return donorPath;
            }

            // Prefer a remaining Buu assets.swf; else copy a previously prepared donor.
            var buu = Path.Combine(build, "expansions", "character", "buu", "assets.swf");
            var legacyDonor = Path.Combine(build, "expansions", "character", "_ui_tpl_donor", "assets.swf");
            string? source = null;
            if (File.Exists(buu)) source = buu;
            else if (File.Exists(legacyDonor)) source = legacyDonor;
            if (source == null)
            {
                progress?.Report("Assets: no Buu/legacy donor assets.swf to prepare.");
                return File.Exists(donorPath) ? donorPath : null;
            }

            Directory.CreateDirectory(donorDir);
            var raw = File.ReadAllBytes(source);
            var empty = new byte[40 * 40 * 4]; // transparent
            var prepared = StageAssetSwap.AppendBitsAndRetargetPlace(
                raw, ExpansionAssetsEditor.TemplateIconShapeId, 40, 40, empty);
            // AppendBits picks new id = max+1; force it to be 27 by checking.
            var newId = StageAssetSwap.MaxBitmapId(prepared);
            if (newId != TemplateIconBitsId)
            {
                // Retarget places of newId → 27 is messy; rename by rewriting place to whatever newId is
                // and record that id in assets.json. Prefer: if newId != 27, update constant usage via json.
                progress?.Report(
                    "Assets: prepared donor icon bits id=" + newId + " (expected " + TemplateIconBitsId + ").");
                // If not 27, copy file anyway; AssembleFromFolder will swap MaxBitmapId under icon sprite.
                File.WriteAllBytes(donorPath, prepared);
                // Patch assets.json template later — for now rewrite Assemble to discover icon bits from sprite 18.
            }
            else
            {
                File.WriteAllBytes(donorPath, prepared);
            }

            progress?.Report("Assets: prepared data/ssf2mm/expansions/assets_donor.swf (icon bits).");
            return donorPath;
        }

        public static bool AssetsLooksIntact(string assetsSwfPath)
        {
            if (string.IsNullOrWhiteSpace(assetsSwfPath) || !File.Exists(assetsSwfPath))
                return false;
            try
            {
                var len = new FileInfo(assetsSwfPath).Length;
                if (len < 1024) return false;
                var head = new byte[Math.Min(8, (int)len)];
                using var fs = File.OpenRead(assetsSwfPath);
                if (fs.Read(head, 0, head.Length) < 3) return false;
                return PressorService.LooksLikeSwf(head);
            }
            catch { return false; }
        }

        private static void WriteAssetsJson(string assetsDir)
        {
            var obj = new JObject
            {
                ["select"] = new JObject
                {
                    ["file"] = "select.png",
                    ["src"] = CssSelectChipPng.SelectSrcFileName,
                    ["width"] = CssSelectChipPng.ChipWidth,
                    ["height"] = CssSelectChipPng.ChipHeight
                },
                ["cssp"] = new JObject { ["file"] = "cssp.png", ["characterId"] = TemplateCsspBitsId, ["width"] = 292, ["height"] = 280 },
                ["charselect"] = new JObject { ["file"] = "charselect.png", ["characterId"] = TemplateCharselectBitsId, ["width"] = 134, ["height"] = 129 },
                ["icon"] = new JObject { ["file"] = "icon.png", ["characterId"] = TemplateIconBitsId, ["width"] = 40, ["height"] = 40 }
            };
            File.WriteAllText(Path.Combine(assetsDir, "assets.json"), obj.ToString(Formatting.Indented));
        }

        private static string? TryBuildRoot(string? characterFolder)
        {
            if (!string.IsNullOrWhiteSpace(characterFolder))
            {
                var parent = Directory.GetParent(characterFolder)?.Parent?.Parent; // character -> expansions -> Build
                if (parent != null && Directory.Exists(Path.Combine(parent.FullName, "expansions", "character")))
                    return parent.FullName;
            }
            try { return ShellWorkspaceService.FindBuildFolder(); }
            catch { return null; }
        }

        /// <summary>True when opaque pixels are nearly all black (silhouette head paint).</summary>
        private static bool IsMostlyBlackOpaque(byte[] bgra)
        {
            var black = 0;
            var color = 0;
            for (var i = 0; i + 3 < bgra.Length; i += 4)
            {
                if (bgra[i + 3] < 8) continue;
                if (bgra[i] < 8 && bgra[i + 1] < 8 && bgra[i + 2] < 8) black++;
                else color++;
            }
            return black > 0 && color * 20 < black;
        }

        private static StageImageTag? TryPaintIcon(
            byte[] fighterBytes, Dictionary<string, int> fMap, string seriesIcon)
        {
            StageImageTag? iconTag = null;
            if (TryResolveSymbolId(fMap, seriesIcon, out var iconSid))
                iconTag = ExpansionAssetsEditor.FindLargestBitsUnder(fighterBytes, iconSid);
            if (iconTag?.Bgra == null)
            {
                var painted = StageBackdrop.ComposeSymbol(fighterBytes, seriesIcon);
                if (painted != null && painted.Value.Bgra != null)
                    iconTag = new StageImageTag(
                        0, painted.Value.Width, painted.Value.Height, painted.Value.Bgra);
            }
            return iconTag;
        }

        private static bool TryResolveSymbolId(Dictionary<string, int> map, string name, out int id)
        {
            if (map.TryGetValue(name, out id)) return true;
            var hit = map.Keys.FirstOrDefault(k =>
                k.Equals(name, StringComparison.OrdinalIgnoreCase)
                || k.EndsWith("." + name, StringComparison.OrdinalIgnoreCase));
            if (hit != null) { id = map[hit]; return true; }
            id = 0;
            return false;
        }

        private static IReadOnlyList<CostumePalettePair> LoadPalettePairs(
            byte[] fighterBytes, string? costumeSourcePath)
        {
            if (!string.IsNullOrWhiteSpace(costumeSourcePath))
            {
                var fromFile = CostumePaletteRecolor.LoadFromFile(costumeSourcePath);
                if (fromFile.Count > 0) return fromFile;
            }
            try
            {
                var plain = SwfPackage.ToSwf(fighterBytes);
                return CostumePaletteRecolor.ParseBasePalettePa(Encoding.ASCII.GetString(plain));
            }
            catch { return Array.Empty<CostumePalettePair>(); }
        }

        /// <summary>Load PNG → BGRA without WPF (STA-safe for console bootstrap).</summary>
        private static (byte[] Bgra, int Width, int Height)? LoadPngBgraCpu(string path)
        {
            try
            {
                using var bmp = new System.Drawing.Bitmap(path);
                var w = bmp.Width;
                var h = bmp.Height;
                var bgra = new byte[w * h * 4];
                for (var y = 0; y < h; y++)
                {
                    for (var x = 0; x < w; x++)
                    {
                        var c = bmp.GetPixel(x, y);
                        var o = (y * w + x) * 4;
                        bgra[o] = c.B;
                        bgra[o + 1] = c.G;
                        bgra[o + 2] = c.R;
                        bgra[o + 3] = c.A;
                    }
                }
                return (bgra, w, h);
            }
            catch
            {
                return null;
            }
        }
    }
}
