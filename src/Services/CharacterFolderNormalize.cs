using System.IO;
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
            "icon.png", "classic.png", "allstar.png", "stock.png", "series_icon.svg",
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
        /// drops litter and assets.swf when folder PNGs exist.
        /// Log: <c>[charfolder] normalize id=</c>
        /// </summary>
        public static bool Apply(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var folderName = Path.GetFileName(characterFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
            var changed = false;
            try
            {
                changed |= MergeCssMeta(characterFolder);
                changed |= CollapseDisplayName(characterFolder);
                changed |= ParkRootArt(characterFolder);
                changed |= FillMissingFromAssetsSwf(characterFolder);
                changed |= EnsureCharselectFromLegacy(characterFolder);
                changed |= MergeSidecarIntoInfo(characterFolder);
                changed |= MigrateClassicJson(characterFolder);
                changed |= DropLitter(characterFolder);
                changed |= DropExtraAssetPngs(characterFolder);
                changed |= DropAssetsSwf(characterFolder);
                changed |= ExpansionInfo.FillMissing(characterFolder);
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
            foreach (var folder in Directory.GetDirectories(root))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_'))
                    continue;
                if (Apply(folder))
                    n++;
            }
            return n;
        }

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
            return removed;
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
            TryDelete(Path.Combine(assets, "name.txt"));
            TryDelete(Path.Combine(characterFolder, "name.txt"));
            TryDelete(Path.Combine(assets, "select_from_head.ok"));
            TryDelete(Path.Combine(characterFolder, "select_from_head.ok"));
            TryDelete(Path.Combine(characterFolder, "costumes.hue.skip"));
            TryDelete(Path.Combine(characterFolder, "assets.swf.ssf2mm.bak"));
            TryDelete(Path.Combine(characterFolder, "css_meta.json"));
            TryDelete(Path.Combine(characterFolder, "classic.json"));

            // 0.9b SSF2Event merge backup once the marker says the SWF is patched.
            var merged = Path.Combine(characterFolder, SwfNineBSsf2Event.MarkerFileName);
            if (File.Exists(merged))
            {
                foreach (var bak in Directory.GetFiles(characterFolder, "*.bak-pre-ssf2event", SearchOption.TopDirectoryOnly))
                    TryDelete(bak);
            }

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
