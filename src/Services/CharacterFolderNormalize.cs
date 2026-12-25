using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Cleans expansion character folders toward the layout on Dev Wiki expansion-character-folder.
    /// </summary>
    public static class CharacterFolderNormalize
    {
        private static readonly string[] RootArtNames =
        {
            "select.png", "select_src.png", "charselect.png", "cssp.png",
            "icon.png", "classic.png", "allstar.png", "stock.png",
            "series_icon.png", "series_icon.svg",
            "name.txt", "select_from_head.ok"
        };

        private static readonly (string File, string Linkage)[] SwfSlots =
        {
            ("cssp.png", "cssp"),
            ("charselect.png", "charselect"),
            ("icon.png", "icon"),
            ("classic.png", "classic"),
            ("allstar.png", "allstar"),
            ("stock.png", "stock"),
            ("select_src.png", "select"),
        };

        /// <summary>
        /// Merges css_meta into info.json, parks root art under assets/, fills missing PNGs from assets.swf,
        /// drops litter and assets.swf when folder PNGs exist, then aligns folder / id / fighter SWF to <c>name</c>.
        /// Log: <c>[charfolder] normalize id=</c> / <c>[charfolder] align id=</c> / <c>[charfolder] rename from= to=</c>
        /// </summary>
        public static bool Apply(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var folderName = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var changed = false;
            try
            {
                changed |= MigrateCssMetaOnly(characterFolder);
                changed |= MigrateDisplayNameOnly(characterFolder);
                changed |= ParkRootArt(characterFolder);
                changed |= FillMissingFromAssetsSwf(characterFolder);
                changed |= EnsureCharselectFromLegacy(characterFolder);
                changed |= MergeSidecarIntoInfo(characterFolder);
                changed |= EnsureSelectFromHeadStamp(characterFolder, "normalize");
                changed |= MigrateClassicJson(characterFolder);
                changed |= DropLitter(characterFolder);
                changed |= DropExtraAssetPngs(characterFolder);
                changed |= DropAssetsSwf(characterFolder);
                changed |= ExpansionInfo.FillMissing(characterFolder);
                changed |= EnsureEngineTag(characterFolder);
                changed |= EnsureHighColorTag(characterFolder);
                changed |= UpgradePlaceholderNameFromSwf(characterFolder);
                changed |= AlignFromDisplayName(characterFolder, out var alignedFolder);
                var normDir = !string.IsNullOrWhiteSpace(alignedFolder) && Directory.Exists(alignedFolder) ? alignedFolder : characterFolder;
                changed |= NormalizeSwfLinkages(normDir);
                if (changed)
                    DebugLogger.Log($"[charfolder] normalize id={folderName}");
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[charfolder] normalize fail id={folderName} {ex.Message}");
            }
            return changed;
        }

        public static int ApplyAll(string shellRoot)
        {
            var root = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            if (!Directory.Exists(root))
                return 0;
            var n = 0;
            // Snapshot first — AlignFromDisplayName may Directory.Move packs mid-pass.
            foreach (var folder in Directory.GetDirectories(root))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_'))
                    continue;
                if (!Directory.Exists(folder))
                    continue;
                if (Apply(folder))
                    n++;
            }
            return n;
        }

        /// <summary>
        /// When <c>info.name</c> is missing or exactly the pack id, set it from the fighter SWF
        /// <c>displayName</c> (e.g. id <c>gohan</c> → name <c>Gohan</c>).
        /// Log: <c>[charfolder] name id= via=swf</c>
        /// </summary>
        public static bool UpgradePlaceholderNameFromSwf(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var info = LoadInfo(characterFolder);
            var id = info["id"]?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(id))
                id = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (string.IsNullOrWhiteSpace(id))
                return false;
            var cur = info["name"]?.ToString()?.Trim() ?? "";
            if (!IsExactPackIdPlaceholder(cur, id))
                return false;
            var swf = FindPrimarySwfOnDisk(characterFolder);
            string? fromSwf = null;
            if (!string.IsNullOrEmpty(swf))
            {
                try
                {
                    fromSwf = ExpansionArtIdentity.ResolveFile(swf, id).DisplayName?.Trim();
                }
                catch
                {
                    fromSwf = null;
                }
            }
            var via = "swf";
            if (string.IsNullOrWhiteSpace(fromSwf) || fromSwf == id)
            {
                // Only auto-title all-lowercase ids (gohan/jotaro). Leave Black_Len alone.
                if (id.Any(char.IsUpper))
                    return false;
                fromSwf = TitleCasePackLabel(id);
                via = "title";
            }
            if (string.IsNullOrWhiteSpace(fromSwf) || fromSwf == id)
                return false;
            if (fromSwf.Equals(id, StringComparison.OrdinalIgnoreCase) || !IsExactPackIdPlaceholder(fromSwf, id))
            {
                info["name"] = fromSwf;
                info.Remove("displayName");
                SaveInfo(characterFolder, info);
                DebugLogger.Log($"[charfolder] name id={id} name={fromSwf} via={via}");
                return true;
            }
            return false;
        }

        /// <summary>gohan → Gohan; metal_sonic → Metal Sonic; leaves mixed-case ids alone.</summary>
        public static string TitleCasePackLabel(string? packId)
        {
            if (string.IsNullOrWhiteSpace(packId))
                return "";
            var parts = packId.Replace('-', '_').Split('_', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return packId;
            for (var i = 0; i < parts.Length; i++)
            {
                var p = parts[i];
                if (p.Length == 0)
                    continue;
                // Already mixed / Title Case — keep.
                if (p.Any(char.IsUpper) && p.Any(char.IsLower))
                    continue;
                parts[i] = char.ToUpperInvariant(p[0]) + (p.Length > 1 ? p[1..].ToLowerInvariant() : "");
            }
            return string.Join(packId.Contains(' ') ? " " : (packId.Contains('-') ? "-" : (packId.Contains('_') ? " " : "")), parts);
        }

        /// <summary>True when name is empty or a raw pack id variant (e.g. underscores/spaces/hyphens, not Title Case).</summary>
        public static bool IsExactPackIdPlaceholder(string? name, string? packId)
        {
            if (string.IsNullOrWhiteSpace(name))
                return true;
            if (string.IsNullOrWhiteSpace(packId))
                return false;
            var normName = name.Trim().Replace(' ', '_').Replace('-', '_');
            var normId = packId.Trim().Replace(' ', '_').Replace('-', '_');
            return normName == normId;
        }

        /// <summary>
        /// Folder from chip <c>name</c>. <c>info.id</c> + fighter <c>&lt;id&gt;.swf</c> from SWF
        /// <c>register("id")</c> when that linkage is real (not <c>data</c>); otherwise from the name.
        /// Skips folder rename on collision or reserved <c>metal</c>.
        /// </summary>
        /// <summary>
        /// Download install: folder and fighter SWF use the display name, <c>assets/</c> is filled
        /// from the mod, and the SSF2Event marker and backup are removed.
        /// </summary>
        public static string PlaceDownloaded(string characterFolder, string? modDirectory)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return characterFolder;
            AlignFromDisplayName(characterFolder, out characterFolder);
            NormalizeSwfLinkages(characterFolder);
            CopyModAssets(modDirectory, characterFolder);
            SwfNineBSsf2Event.DeleteMergeFiles(characterFolder);
            DeleteDownloadLitter(characterFolder);
            var leaf = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            DebugLogger.Log($"[charfolder] download folder={leaf} assets={CountAssets(characterFolder)}");
            return characterFolder;
        }

        private static int CountAssets(string characterFolder)
        {
            var assets = Path.Combine(characterFolder, "assets");
            if (!Directory.Exists(assets))
                return 0;
            return Directory.GetFiles(assets, "*", SearchOption.AllDirectories).Length;
        }

        private static readonly HashSet<string> SkippedAssetExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".zip", ".rar", ".7z", ".tar", ".gz",
            ".exe", ".msi", ".dll", ".bat", ".ps1", ".cmd",
            ".fla", ".xfl",
            ".mp4", ".mkv", ".avi", ".mov",
            ".iso", ".bin", ".cia", ".3ds", ".nds"
        };

        private static readonly HashSet<string> RootSidecarFileNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "costumes.json", "costume.json", "costume.as", "costumes.as", "metal.as", "Misc.as",
            "settings.json", "info.json", "credits.txt", "announcer.mp3",
            "stock.png", "pa.png", "select.png", "select_src.png", "icon.png",
            "README.txt", "README.md"
        };

        private static bool IsTempExtractDirectory(string fullPath)
        {
            var normalized = fullPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            var sysTemp = Path.GetFullPath(Path.GetTempPath())
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            if (normalized.StartsWith(sysTemp, StringComparison.OrdinalIgnoreCase))
                return true;

            var appTemp = Path.GetFullPath(Path.Combine(AppPaths.AppDataDir, "temp"))
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            return normalized.StartsWith(appTemp, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Copies archive assets into the character folder while skipping archives/binaries
        /// and avoiding recursive dumps when importing a loose SWF from a user folder (e.g. Downloads).
        /// </summary>
        private static void CopyModAssets(string? modDirectory, string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(modDirectory) || !Directory.Exists(modDirectory))
                return;
            var root = Path.GetFullPath(modDirectory);
            var destRoot = Path.GetFullPath(characterFolder);
            if (string.Equals(root, destRoot, StringComparison.OrdinalIgnoreCase))
                return;

            if (!IsTempExtractDirectory(root))
            {
                foreach (var file in Directory.GetFiles(root, "*", SearchOption.TopDirectoryOnly))
                {
                    var name = Path.GetFileName(file);
                    if (!RootSidecarFileNames.Contains(name))
                        continue;
                    if (SkippedAssetExtensions.Contains(Path.GetExtension(file)) || IsInstallLitter(name))
                        continue;
                    File.Copy(file, Path.Combine(destRoot, name), overwrite: true);
                }
                var assetsSub = Path.Combine(root, "assets");
                if (Directory.Exists(assetsSub))
                {
                    foreach (var file in Directory.GetFiles(assetsSub, "*", SearchOption.AllDirectories))
                    {
                        var rel = Path.GetRelativePath(root, file);
                        if (SkippedAssetExtensions.Contains(Path.GetExtension(file)) || IsInstallLitter(rel))
                            continue;
                        var target = Path.Combine(destRoot, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        File.Copy(file, target, overwrite: true);
                    }
                }
                return;
            }

            foreach (var file in Directory.GetFiles(root, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(root, file);
                if (SkippedAssetExtensions.Contains(Path.GetExtension(file))
                    || IsInstallLitter(rel)
                    || IsPrimarySwf(rel))
                    continue;
                var target = Path.Combine(destRoot, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }
        }

        private static bool IsInstallLitter(string relativePath)
        {
            var name = Path.GetFileName(relativePath);
            if (name.Equals(".ssf2event-merged", StringComparison.OrdinalIgnoreCase))
                return true;
            return name.EndsWith(".bak-pre-ssf2event", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsPrimarySwf(string relativePath)
        {
            return !relativePath.Contains(Path.DirectorySeparatorChar)
                && !relativePath.Contains(Path.AltDirectorySeparatorChar)
                && (relativePath.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)
                    || relativePath.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase));
        }

        private static readonly HashSet<string> VanillaRosterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "bandanadee", "blackmage", "bomberman", "bowser", "captainfalcon", "chibirobo",
            "donkeykong", "falco", "fox", "ganondorf", "goku", "ichigo", "ike", "isaac",
            "jigglypuff", "kirby", "krystal", "link", "lloyd", "lucario", "luffy", "luigi",
            "mario", "marth", "megaman", "metaknight", "mrgameandwatch", "naruto", "ness",
            "pacman", "peach", "pichu", "pikachu", "pit", "rayman", "ryu", "samus",
            "sandbag", "sheik", "simon", "sonic", "sora", "tails", "waluigi", "wario",
            "yoshi", "zelda", "zerosuitsamus"
        };

        internal static bool IsVanillaRosterId(string id) =>
            !string.IsNullOrWhiteSpace(id) && VanillaRosterIds.Contains(id.Trim());

        private static bool NormalizeSwfLinkages(string characterFolder)
        {
            var swf = FindPrimarySwfOnDisk(characterFolder);
            if (string.IsNullOrEmpty(swf))
                return false;
            var info = LoadInfo(characterFolder);
            var id = info["id"]?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(id))
                id = ReadSwfRegisterId(characterFolder);
            if (string.IsNullOrWhiteSpace(id))
                return false;
            return SwfLinkageNormalizer.NormalizeCharacterSwf(swf, id, out _);
        }

        public static bool AlignFromDisplayName(string characterFolder, out string alignedFolder)
        {
            alignedFolder = characterFolder;
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var info = LoadInfo(characterFolder);
            var display = info["name"]?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(display))
                return false;

            string wantFolder;
            string wantId;
            string via;
            try
            {
                wantFolder = ShellCharacterCloneService.ExpansionFolderName(display, display);
                var fromName = ShellCharacterCloneService.ExpansionGameId(wantFolder);
                var fromSwf = ReadSwfRegisterId(characterFolder);
                if (!string.IsNullOrWhiteSpace(fromSwf) && !IsVanillaRosterId(fromSwf!))
                {
                    wantId = fromSwf!;
                    via = "swf";
                    if (!wantId.Equals(fromName, StringComparison.OrdinalIgnoreCase))
                        wantFolder = ShellCharacterCloneService.ImportFolderName(display, wantId);
                }
                else
                {
                    wantId = fromName;
                    via = "name";
                }
            }
            catch (Exception ex)
            {
                DebugLogger.Log($"[charfolder] align skip id={Path.GetFileName(characterFolder)} {ex.Message}");
                return false;
            }

            if (ShellCharacterCloneService.IsReservedExpansionId(wantId))
            {
                DebugLogger.Log($"[charfolder] align skip reserved id={wantId}");
                return false;
            }

            var dirty = false;
            var curId = info["id"]?.ToString()?.Trim() ?? "";
            if (!curId.Equals(wantId, StringComparison.Ordinal))
            {
                info["id"] = wantId;
                SaveInfo(characterFolder, info);
                dirty = true;
                DebugLogger.Log($"[charfolder] align id={wantId} name={display} via={via}");
            }

            var swf = FindPrimarySwfOnDisk(characterFolder);
            if (!string.IsNullOrEmpty(swf))
            {
                var baseName = Path.GetFileNameWithoutExtension(swf)!;
                if (!baseName.Equals(wantFolder, StringComparison.OrdinalIgnoreCase))
                {
                    var dest = Path.Combine(characterFolder, wantFolder + ".swf");
                    var samePathIgnoreCase = string.Equals(swf, dest, StringComparison.OrdinalIgnoreCase);
                    if (File.Exists(dest) && !samePathIgnoreCase)
                    {
                        DebugLogger.Log($"[charfolder] align swf skip id={wantId} dest exists");
                    }
                    else
                    {
                        try
                        {
                            // Windows: knuckles.swf → Knuckles.swf — rewrite so NTFS stores the new casing.
                            if (samePathIgnoreCase)
                            {
                                var bytes = File.ReadAllBytes(swf);
                                File.Delete(swf);
                                File.WriteAllBytes(dest, bytes);
                            }
                            else
                            {
                                File.Move(swf, dest);
                            }
                            dirty = true;
                            DebugLogger.Log($"[charfolder] align swf {baseName}.swf -> {wantFolder}.swf");
                        }
                        catch (Exception ex)
                        {
                            DebugLogger.Log($"[charfolder] align swf fail id={wantId} {ex.Message}");
                        }
                    }
                }
            }

            var curFolder = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            if (!curFolder.Equals(wantFolder, StringComparison.Ordinal))
            {
                var parent = Path.GetDirectoryName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (string.IsNullOrEmpty(parent))
                    return dirty;
                var destFolder = Path.Combine(parent, wantFolder);
                var sameFolderIgnoreCase = curFolder.Equals(wantFolder, StringComparison.OrdinalIgnoreCase);
                if (Directory.Exists(destFolder) && !sameFolderIgnoreCase)
                {
                    var destInfo = LoadInfo(destFolder);
                    var destId = destInfo["id"]?.ToString()?.Trim() ?? "";
                    var destSwf = FindPrimarySwfOnDisk(destFolder);
                    var sameCharacter = string.IsNullOrEmpty(destSwf)
                        || (!string.IsNullOrEmpty(destId) && destId.Equals(wantId, StringComparison.OrdinalIgnoreCase));
                    if (!sameCharacter)
                    {
                        DebugLogger.Log($"[charfolder] rename skip conflict from={curFolder} to={wantFolder} id={wantId} destId={destId}");
                        return dirty;
                    }
                    foreach (var file in Directory.GetFiles(characterFolder, "*", SearchOption.AllDirectories))
                    {
                        var rel = Path.GetRelativePath(characterFolder, file);
                        var target = Path.Combine(destFolder, rel);
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        File.Copy(file, target, overwrite: true);
                    }
                    Directory.Delete(characterFolder, true);
                    alignedFolder = destFolder;
                    DebugLogger.Log($"[charfolder] rename merge from={curFolder} to={wantFolder}");
                    return true;
                }
                try
                {
                    if (sameFolderIgnoreCase)
                    {
                        var tmp = Path.Combine(parent, wantFolder + ".__align__");
                        if (Directory.Exists(tmp))
                            Directory.Delete(tmp, true);
                        Directory.Move(characterFolder, tmp);
                        Directory.Move(tmp, destFolder);
                    }
                    else
                    {
                        Directory.Move(characterFolder, destFolder);
                    }
                    alignedFolder = destFolder;
                    dirty = true;
                    DebugLogger.Log($"[charfolder] rename from={curFolder} to={wantFolder}");
                }
                catch (Exception ex)
                {
                    DebugLogger.Log($"[charfolder] rename fail from={curFolder} to={wantFolder} {ex.Message}");
                }
            }

            return dirty;
        }

        public static bool MigrateCssMetaOnly(string characterFolder) => MergeCssMeta(characterFolder);

        public static bool MigrateDisplayNameOnly(string characterFolder) => CollapseDisplayName(characterFolder);

        private static bool MergeCssMeta(string characterFolder)
        {
            var metaPath = Path.Combine(characterFolder, "css_meta.json");
            if (!File.Exists(metaPath))
                return false;
            JObject meta;
            try
            {
                meta = JObject.Parse(File.ReadAllText(metaPath));
            }
            catch
            {
                return false;
            }
            var info = LoadInfo(characterFolder);
            var dirty = false;
            foreach (var key in new[] { "id", "seriesIcon", "oldassets", "oldassetid" })
            {
                if (meta[key] == null || meta[key]!.Type == JTokenType.Null)
                    continue;
                if (info[key] == null || string.IsNullOrWhiteSpace(info[key]?.ToString()))
                {
                    info[key] = meta[key]!.DeepClone();
                    dirty = true;
                }
            }
            if (string.IsNullOrWhiteSpace(info["name"]?.ToString()))
            {
                var fromMeta = meta["name"]?.ToString() ?? meta["displayName"]?.ToString();
                if (!string.IsNullOrWhiteSpace(fromMeta))
                {
                    info["name"] = fromMeta;
                    dirty = true;
                }
            }
            if (info["displayName"] != null)
            {
                info.Remove("displayName");
                dirty = true;
            }
            if (dirty || !File.Exists(Path.Combine(characterFolder, "info.json")))
                SaveInfo(characterFolder, info);
            try
            {
                File.Delete(metaPath);
            }
            catch
            {
                return dirty;
            }
            return true;
        }

        /// <summary>Move legacy <c>displayName</c> into <c>name</c> and drop the duplicate key.</summary>
        private static bool CollapseDisplayName(string characterFolder)
        {
            var info = LoadInfo(characterFolder);
            var dirty = false;
            var display = info["displayName"]?.ToString()?.Trim();
            if (!string.IsNullOrEmpty(display))
            {
                if (string.IsNullOrWhiteSpace(info["name"]?.ToString()))
                    info["name"] = display;
                info.Remove("displayName");
                dirty = true;
            }
            else if (info["displayName"] != null)
            {
                info.Remove("displayName");
                dirty = true;
            }
            if (dirty)
                SaveInfo(characterFolder, info);
            return dirty;
        }

        private static bool ParkRootArt(string characterFolder)
        {
            var assets = Path.Combine(characterFolder, "assets");
            var moved = false;
            foreach (var name in RootArtNames)
            {
                var root = Path.Combine(characterFolder, name);
                if (!File.Exists(root))
                    continue;
                Directory.CreateDirectory(assets);
                var dest = Path.Combine(assets, name);
                if (!File.Exists(dest) || new FileInfo(dest).Length <= 64)
                {
                    if (File.Exists(dest))
                        File.Delete(dest);
                    File.Move(root, dest);
                }
                else
                {
                    try { File.Delete(root); } catch { /* locked */ }
                }
                moved = true;
            }
            return moved;
        }

        /// <summary>
        /// Pulls missing UI PNGs out of assets.swf / assets.swf.ssf2mm.bak before the SWF is dropped.
        /// </summary>
        private static bool FillMissingFromAssetsSwf(string characterFolder)
        {
            var assetsDir = Path.Combine(characterFolder, "assets");
            Directory.CreateDirectory(assetsDir);
            var swf = Path.Combine(characterFolder, "assets.swf");
            if (!File.Exists(swf))
                swf = Path.Combine(characterFolder, "assets.swf.ssf2mm.bak");
            if (!File.Exists(swf))
                return false;

            byte[] bytes;
            try { bytes = File.ReadAllBytes(swf); }
            catch { return false; }

            var dirty = false;
            foreach (var (file, linkage) in SwfSlots)
            {
                var dest = Path.Combine(assetsDir, file);
                if (File.Exists(dest) && new FileInfo(dest).Length > 64)
                    continue;
                try
                {
                    var painted = StageBackdrop.ComposeSymbol(bytes, linkage);
                    if (painted?.Bgra == null || painted.Value.Width <= 0)
                        continue;
                    ExpansionAssetsEditor.WriteBgraPng(
                        dest, painted.Value.Bgra, painted.Value.Width, painted.Value.Height);
                    dirty = true;
                }
                catch { /* skip slot */ }
            }

            dirty |= EnsureCharselectFromLegacy(characterFolder);
            return dirty;
        }

        /// <summary>
        /// Prefer charselect.png; promote select_src / cssp only when charselect is missing.
        /// </summary>
        private static bool EnsureCharselectFromLegacy(string characterFolder)
        {
            var assetsDir = Path.Combine(characterFolder, "assets");
            if (!Directory.Exists(assetsDir))
                return false;
            var charselect = Path.Combine(assetsDir, "charselect.png");
            if (Usable(charselect))
                return false;
            var selectSrc = Path.Combine(assetsDir, "select_src.png");
            var cssp = Path.Combine(assetsDir, "cssp.png");
            if (Usable(selectSrc))
                return CopyIfMissing(selectSrc, charselect);
            if (Usable(cssp))
                return CopyIfMissing(cssp, charselect);
            return false;
        }

        /// <summary>
        /// assets/ keeps select + charselect + series_icon; also select_src (stock temp) and stock.png.
        /// </summary>
        private static bool DropExtraAssetPngs(string characterFolder)
        {
            var assetsDir = Path.Combine(characterFolder, "assets");
            if (!Directory.Exists(assetsDir))
                return false;
            var charselect = Path.Combine(assetsDir, "charselect.png");
            var select = Path.Combine(assetsDir, "select.png");
            if (!Usable(charselect) || !Usable(select))
                return false;
            var removed = false;
            // Keep select_src / stock. Keep classic.png / allstar.png (win-screen PA stamps).
            // cssp.png is a duplicate of charselect for expansions — drop it.
            // series_icon.svg is legacy once series_icon.png exists.
            foreach (var name in new[]
            {
                "cssp.png",
                "icon.png", "congrats.png"
            })
            {
                var path = Path.Combine(assetsDir, name);
                if (!File.Exists(path))
                    continue;
                try
                {
                    File.Delete(path);
                    removed = true;
                }
                catch { /* locked */ }
            }
            var seriesPng = Path.Combine(assetsDir, "series_icon.png");
            var seriesSvg = Path.Combine(assetsDir, "series_icon.svg");
            if (Usable(seriesPng) && LooksLikePng(seriesPng) && File.Exists(seriesSvg))
            {
                try { File.Delete(seriesSvg); removed = true; } catch { /* locked */ }
            }
            return removed;
        }

        private static bool LooksLikePng(string path)
        {
            try
            {
                using var fs = File.OpenRead(path);
                if (fs.Length < 8) return false;
                var b = new byte[8];
                if (fs.Read(b, 0, 8) < 8) return false;
                return b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47;
            }
            catch { return false; }
        }

        private static bool Usable(string path) =>
            File.Exists(path) && new FileInfo(path).Length > 64;

        private static bool CopyIfMissing(string source, string dest)
        {
            if (!File.Exists(source) || (File.Exists(dest) && new FileInfo(dest).Length > 64))
                return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(source, dest, overwrite: true);
                return true;
            }
            catch { return false; }
        }

        private static bool MergeSidecarIntoInfo(string characterFolder)
        {
            var info = LoadInfo(characterFolder);
            var dirty = false;
            var assets = Path.Combine(characterFolder, "assets");
            var nameTxt = Path.Combine(assets, "name.txt");
            if (!File.Exists(nameTxt))
                nameTxt = Path.Combine(characterFolder, "name.txt");
            if (File.Exists(nameTxt))
            {
                try
                {
                    var label = File.ReadAllText(nameTxt).Trim();
                    if (!string.IsNullOrEmpty(label)
                        && string.IsNullOrWhiteSpace(info["name"]?.ToString()))
                    {
                        info["name"] = label;
                        dirty = true;
                    }
                }
                catch { /* ignore */ }
            }

            var ok = Path.Combine(assets, "select_from_head.ok");
            if (!File.Exists(ok))
                ok = Path.Combine(characterFolder, "select_from_head.ok");
            if (File.Exists(ok))
            {
                if (info["selectFromHead"] == null || info["selectFromHead"]!.Type == JTokenType.Null
                    || string.IsNullOrWhiteSpace(info["selectFromHead"]?.ToString())
                    || info["selectFromHead"]!.Type == JTokenType.Boolean && info["selectFromHead"]!.Value<bool>() == false)
                {
                    try
                    {
                        var body = File.ReadAllText(ok).Trim();
                        info["selectFromHead"] = string.IsNullOrEmpty(body) ? true : (JToken)body;
                    }
                    catch
                    {
                        info["selectFromHead"] = true;
                    }
                    dirty = true;
                }
            }

            if (dirty)
                SaveInfo(characterFolder, info);
            return dirty;
        }

        /// <summary>
        /// When <c>assets/select.png</c> already exists (FMC misc / Soft extract), set
        /// <c>info.json</c> <c>selectFromHead</c> so Flash <c>hasStamp</c> skips boot rebake.
        /// </summary>
        public static bool EnsureSelectFromHeadStamp(string characterFolder, string? via = null)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var select = Path.Combine(characterFolder, "assets", "select.png");
            if (!SoftExtractService.IsCssSelectChip(select))
                return false;
            var info = LoadInfo(characterFolder);
            if (info["selectFromHead"] != null
                && info["selectFromHead"]!.Type != JTokenType.Null
                && !(info["selectFromHead"]!.Type == JTokenType.Boolean && info["selectFromHead"]!.Value<bool>() == false)
                && !string.IsNullOrWhiteSpace(info["selectFromHead"]?.ToString()))
            {
                return false;
            }
            info["selectFromHead"] = string.IsNullOrWhiteSpace(via) ? true : (JToken)("via=" + via.Trim());
            SaveInfo(characterFolder, info);
            return true;
        }

        /// <summary>Moves legacy classic.json into info.json classicMode, then deletes the file.</summary>
        private static bool MigrateClassicJson(string characterFolder)
        {
            var classicPath = Path.Combine(characterFolder, "classic.json");
            if (!File.Exists(classicPath))
                return false;
            JObject classic;
            try
            {
                classic = JObject.Parse(File.ReadAllText(classicPath));
            }
            catch
            {
                try { File.Delete(classicPath); } catch { /* locked */ }
                return true;
            }
            var info = LoadInfo(characterFolder);
            if (info["classicMode"] == null || info["classicMode"]!.Type == JTokenType.Null)
            {
                var mode = new JObject();
                if (classic["series"] != null)
                    mode["series"] = classic["series"]!.DeepClone();
                if (classic["teammates"] != null)
                    mode["teammates"] = classic["teammates"]!.DeepClone();
                if (classic["stages"] != null)
                    mode["stages"] = classic["stages"]!.DeepClone();
                if (classic["addToSeriesCharacters"] != null)
                    mode["addToSeriesCharacters"] = classic["addToSeriesCharacters"]!.DeepClone();
                info["classicMode"] = mode;
                SaveInfo(characterFolder, info);
            }
            try { File.Delete(classicPath); } catch { /* locked */ }
            return true;
        }

        private static void DeleteDownloadLitter(string characterFolder)
        {
            var marker = Path.Combine(characterFolder, SwfNineBSsf2Event.MarkerFileName);
            if (File.Exists(marker))
            {
                try { File.Delete(marker); } catch { }
            }
            foreach (var bak in Directory.GetFiles(characterFolder, "*.bak-pre-ssf2event", SearchOption.AllDirectories))
            {
                try { File.Delete(bak); } catch { }
            }
        }

        private static bool DropLitter(string characterFolder)
        {
            var removed = false;
            void TryDelete(string path)
            {
                if (!File.Exists(path))
                    return;
                try { File.Delete(path); removed = true; } catch { /* locked */ }
            }

            var assets = Path.Combine(characterFolder, "assets");
            // Root PA.png is a workshop leftover. Shell reads assets/charselect.png.
            if (File.Exists(Path.Combine(assets, "charselect.png")) || File.Exists(Path.Combine(assets, "select.png")))
                TryDelete(Path.Combine(characterFolder, "PA.png"));
            TryDelete(Path.Combine(assets, "name.txt"));
            TryDelete(Path.Combine(characterFolder, "name.txt"));
            TryDelete(Path.Combine(assets, "select_from_head.ok"));
            TryDelete(Path.Combine(characterFolder, "select_from_head.ok"));
            TryDelete(Path.Combine(characterFolder, "costumes.hue.skip"));
            TryDelete(Path.Combine(characterFolder, "assets.swf.ssf2mm.bak"));
            TryDelete(Path.Combine(characterFolder, "css_meta.json"));
            TryDelete(Path.Combine(characterFolder, "classic.json"));

            TryDelete(Path.Combine(characterFolder, SwfNineBSsf2Event.MarkerFileName));
            foreach (var bak in Directory.GetFiles(characterFolder, "*.bak-pre-ssf2event", SearchOption.TopDirectoryOnly))
                TryDelete(bak);

            // FLA / misc step backups left beside the pack.
            foreach (var bak in Directory.GetFiles(characterFolder, "*.bak", SearchOption.TopDirectoryOnly))
            {
                var name = Path.GetFileName(bak);
                if (name.EndsWith(".ssf2mm.bak", StringComparison.OrdinalIgnoreCase)
                    || name.EndsWith(".swf.bak", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("assets.swf.ssf2mm.bak", StringComparison.OrdinalIgnoreCase))
                    TryDelete(bak);
            }
            if (Directory.Exists(assets))
            {
                foreach (var bak in Directory.GetFiles(assets, "*.bak", SearchOption.TopDirectoryOnly))
                    TryDelete(bak);
            }
            return removed;
        }

        /// <summary>Removes assets.swf / assets_*.swf once assets/select.png is a usable stamp.</summary>
        public static bool DropAssetsSwf(string characterFolder)
        {
            var stamped = Path.Combine(characterFolder, "assets", "select.png");
            if (!File.Exists(stamped) || new FileInfo(stamped).Length <= 64)
                return false;
            var removed = false;
            foreach (var file in Directory.GetFiles(characterFolder, "*.swf"))
            {
                var name = Path.GetFileName(file);
                if (!name.Equals("assets.swf", StringComparison.OrdinalIgnoreCase)
                    && !name.StartsWith("assets_", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    File.Delete(file);
                    removed = true;
                }
                catch { /* locked */ }
            }
            var bak = Path.Combine(characterFolder, "assets.swf.ssf2mm.bak");
            if (File.Exists(bak))
            {
                try { File.Delete(bak); removed = true; } catch { /* locked */ }
            }
            return removed;
        }

        private static readonly HashSet<string> GenericSwfStems = new(StringComparer.OrdinalIgnoreCase)
        {
            "data", "character", "main", "fighter", "char", "pack", "swf"
        };

        /// <summary>SWF <c>register("id")</c> when that linkage is a real pack id (not <c>data</c>).</summary>
        private static string? ReadSwfRegisterId(string characterFolder)
        {
            var swf = FindPrimarySwfOnDisk(characterFolder);
            if (string.IsNullOrEmpty(swf) || !File.Exists(swf))
                return null;
            try
            {
                var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swf));
                // Prefer the real ABC register("id", ...) call so short ids (e.g. "X", "X2") and
                // cloned ids aren't overridden by leftover donor *_fla roots in ReadImportIdentity.
                foreach (var (key, value) in SwfPackage.RegisterCalls(bytes))
                {
                    if (!string.Equals(key, "id", StringComparison.Ordinal))
                        continue;
                    var regId = (value ?? "").Trim();
                    if (!string.IsNullOrWhiteSpace(regId)
                        && CharacterCloneService.IsPlainLinkage(regId)
                        && !GenericSwfStems.Contains(regId))
                        return regId;
                }
                var (linkage, _) = CharacterCloneService.ReadImportIdentity(bytes);
                if (string.IsNullOrWhiteSpace(linkage)
                    || !CharacterCloneService.IsPlainLinkage(linkage)
                    || GenericSwfStems.Contains(linkage))
                    return null;
                return linkage;
            }
            catch
            {
                return null;
            }
        }

        /// <summary>Primary fighter SWF with the casing NTFS actually stores (not a constructed path).</summary>
        private static string? FindPrimarySwfOnDisk(string characterFolder)
        {
            if (!Directory.Exists(characterFolder))
                return null;
            string? fallback = null;
            foreach (var file in Directory.GetFiles(characterFolder, "*.swf"))
            {
                var name = Path.GetFileName(file);
                if (name.Equals("assets.swf", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (name.StartsWith("assets_", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (name.EndsWith(".ssf2mm.bak", StringComparison.OrdinalIgnoreCase))
                    continue;
                var stem = Path.GetFileNameWithoutExtension(name);
                if (GenericSwfStems.Contains(stem))
                {
                    fallback ??= file;
                    continue;
                }
                return file;
            }
            return fallback;
        }

        /// <summary>Mark <c>info.json</c> with <c>engine</c> (<c>"v09b"</c>/<c>"beta"</c>) and <c>v09b</c> boolean.</summary>
        public static bool EnsureEngineTag(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var info = LoadInfo(characterFolder);
            var hasEngine = info["engine"] != null && !string.IsNullOrWhiteSpace(info["engine"]!.ToString());
            var hasBool = info["v09b"] != null && info["v09b"]!.Type == JTokenType.Boolean;
            if (hasEngine && hasBool)
                return false;

            var swf = FindPrimarySwfOnDisk(characterFolder)
                ?? Directory.EnumerateFiles(characterFolder, "*.ssf").FirstOrDefault();
            if (string.IsNullOrEmpty(swf))
                return false;

            var isV9b = false;
            try
            {
                var bytes = SwfPackage.ToSwf(File.ReadAllBytes(swf));
                isV9b = bytes.AsSpan().IndexOf("getChar1"u8) >= 0;
            }
            catch
            {
                return false;
            }

            info["engine"] = isV9b ? "v09b" : "beta";
            info["v09b"] = isV9b;
            SaveInfo(characterFolder, info);
            return true;
        }

        /// <summary>Mark <c>info.json</c> with <c>highColor</c> boolean (true when base paletteSwap is empty and charselect.png has &gt; 512 unique colors).</summary>
        public static bool EnsureHighColorTag(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var info = LoadInfo(characterFolder);
            if (info["highColor"] != null && info["highColor"]!.Type == JTokenType.Boolean)
                return false;

            var hasBaseColors = false;
            var costumesPath = Path.Combine(characterFolder, "costumes.json");
            if (File.Exists(costumesPath))
            {
                try
                {
                    var tok = JToken.Parse(File.ReadAllText(costumesPath));
                    var arr = tok as JArray ?? tok["costumes"] as JArray;
                    if (arr != null && arr.Count > 0)
                    {
                        var baseObj = arr.OfType<JObject>().FirstOrDefault(o => o["base"]?.Value<bool>() == true)
                            ?? arr.OfType<JObject>().FirstOrDefault();
                        var psColors = baseObj?["paletteSwap"]?["colors"] as JArray;
                        if (psColors != null && psColors.Count > 0)
                            hasBaseColors = true;
                    }
                }
                catch { }
            }

            var highColor = false;
            if (!hasBaseColors)
            {
                var csPng = Path.Combine(characterFolder, "assets", "charselect.png");
                if (File.Exists(csPng))
                {
                    try
                    {
                        using var fs = new FileStream(csPng, FileMode.Open, FileAccess.Read, FileShare.Read);
                        var decoder = System.Windows.Media.Imaging.BitmapDecoder.Create(
                            fs,
                            System.Windows.Media.Imaging.BitmapCreateOptions.PreservePixelFormat,
                            System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
                        var frame = decoder.Frames[0];
                        var fmt = new System.Windows.Media.Imaging.FormatConvertedBitmap(
                            frame, System.Windows.Media.PixelFormats.Bgra32, null, 0);
                        int w = fmt.PixelWidth;
                        int h = fmt.PixelHeight;
                        var px = new byte[w * h * 4];
                        fmt.CopyPixels(px, w * 4, 0);
                        var uniq = new HashSet<int>();
                        for (int idx = 0; idx < px.Length; idx += 4)
                        {
                            if (px[idx + 3] == 0) continue;
                            int rgb = (px[idx + 2] << 16) | (px[idx + 1] << 8) | px[idx];
                            uniq.Add(rgb);
                            if (uniq.Count > 512)
                            {
                                highColor = true;
                                break;
                            }
                        }
                    }
                    catch { }
                }
            }

            info["highColor"] = highColor;
            SaveInfo(characterFolder, info);
            return true;
        }

        private static JObject LoadInfo(string characterFolder)
        {
            var infoPath = Path.Combine(characterFolder, "info.json");
            try
            {
                if (File.Exists(infoPath))
                    return JObject.Parse(File.ReadAllText(infoPath));
            }
            catch { /* fresh */ }
            return new JObject();
        }

        private static void SaveInfo(string characterFolder, JObject info)
        {
            var infoPath = Path.Combine(characterFolder, "info.json");
            File.WriteAllText(infoPath, info.ToString(Formatting.Indented));
        }
    }
}
