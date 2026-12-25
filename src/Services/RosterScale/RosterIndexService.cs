using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services.RosterScale
{
    /// <summary>
    /// Writes <c>expansions/state/roster-index.json</c> for Shell roster-scale load.
    /// Kill-switch: <c>expansions/state/roster-scale.off</c> (Shell skips the fast path).
    /// </summary>
    public static class RosterIndexService
    {
        public const string FileName = RosterManifestIndex.FileName;
        public const string KillSwitchFileName = "roster-scale.off";
        public const string FixturePagesFileName = "roster-scale-pages.json";

        public static string IndexPath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), FileName);

        public static string KillSwitchPath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), KillSwitchFileName);

        public static string FixturePagesPath(string installRoot) =>
            Path.Combine(ShellWorkspaceService.StateDirectory(installRoot), FixturePagesFileName);

        public static string CharacterRoot(string installRoot) =>
            ShellWorkspaceService.CharacterExpansionsDirectory(installRoot);

        /// <summary>
        /// Full rebuild from folders (migrate / Check install / soft-extract complete).
        /// Paths in the index are relative to the install root using forward slashes.
        /// </summary>
        public static RosterManifestIndex RebuildFromFolders(string installRoot)
        {
            var root = CharacterRoot(installRoot);
            var index = new RosterManifestIndex();
            if (!Directory.Exists(root))
            {
                Save(installRoot, index);
                return index;
            }
            foreach (var dir in Directory.EnumerateDirectories(root))
            {
                var name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(name) || name.StartsWith('_') || name.StartsWith('.'))
                    continue;
                // Skip pure synthetic scale packs under a dedicated prefix only when rebuilding real?
                // Include all — scale packs are real folders for the live fixture.
                var entry = EntryFromFolder(installRoot, dir, name);
                if (entry != null)
                    index.Register(entry);
            }
            Save(installRoot, index);
            DebugLogger.Log($"[roster_index] rebuild n={index.Count} path={IndexPath(installRoot)}");
            return index;
        }

        /// <summary>Upsert one pack after install; creates index from folders if missing.</summary>
        public static void UpsertPack(string installRoot, string folderOrId)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || string.IsNullOrWhiteSpace(folderOrId))
                return;
            var root = CharacterRoot(installRoot);
            var leaf = folderOrId.Replace('\\', '/').Split('/', StringSplitOptions.RemoveEmptyEntries)[^1];
            var dir = Path.Combine(root, leaf);
            if (!Directory.Exists(dir) && Directory.Exists(root))
            {
                var san = Sanitize(leaf);
                dir = Directory.GetDirectories(root).FirstOrDefault(d =>
                {
                    var n = Path.GetFileName(d);
                    return n.Equals(leaf, StringComparison.OrdinalIgnoreCase)
                        || Sanitize(n).Equals(san, StringComparison.OrdinalIgnoreCase);
                }) ?? dir;
            }
            if (!Directory.Exists(dir))
                return;
            var path = IndexPath(installRoot);
            var index = File.Exists(path) ? RosterManifestIndex.Load(path) : new RosterManifestIndex();
            if (index.Count == 0 && Directory.Exists(root))
            {
                RebuildFromFolders(installRoot);
                return;
            }
            var entry = EntryFromFolder(installRoot, dir, Path.GetFileName(dir)!);
            if (entry != null)
            {
                index.Register(entry, overwrite: true);
                Save(installRoot, index);
                DebugLogger.Log($"[roster_index] upsert id={entry.Id}");
            }
        }

        /// <summary>Ensure index exists (one-shot migrate). Rebuilds stale schema versions that included alts.</summary>
        public static RosterManifestIndex EnsureIndex(string installRoot)
        {
            var path = IndexPath(installRoot);
            if (File.Exists(path))
            {
                var existing = RosterManifestIndex.Load(path);
                if (existing.Count > 0 && existing.Version >= RosterManifestIndex.CurrentVersion)
                    return existing;
            }
            return RebuildFromFolders(installRoot);
        }

        public static void Save(string installRoot, RosterManifestIndex index)
        {
            ShellWorkspaceService.EnsureRuntimeState(installRoot);
            index.Save(IndexPath(installRoot));
        }

        public static RosterEntry? EntryFromFolder(string installRoot, string dir, string folderName)
        {
            string? infoId = null;
            string display = folderName;
            bool stamp = false;
            bool? infoV9b = null;
            bool infoHighColor = false;
            bool isEcho = false;
            try
            {
                var infoPath = Path.Combine(dir, "info.json");
                if (File.Exists(infoPath))
                {
                    using var doc = JsonDocument.Parse(File.ReadAllText(infoPath));
                    var root = doc.RootElement;
                    if (root.TryGetProperty("enabled", out var enabledEl)
                        && enabledEl.ValueKind == JsonValueKind.False)
                        return null;
                    isEcho = root.TryGetProperty("altKind", out var kindEl)
                        && kindEl.ValueKind == JsonValueKind.String
                        && string.Equals(kindEl.GetString()?.Trim(), "echo", StringComparison.OrdinalIgnoreCase);
                    if (!isEcho
                        && root.TryGetProperty("alts", out var altsEl)
                        && altsEl.ValueKind == JsonValueKind.String
                        && !string.IsNullOrWhiteSpace(altsEl.GetString()))
                        return null;
                    if (root.TryGetProperty("id", out var idEl))
                        infoId = idEl.GetString()?.Trim();
                    if (root.TryGetProperty("name", out var nameEl))
                    {
                        var n = nameEl.GetString()?.Trim();
                        if (!string.IsNullOrEmpty(n))
                            display = n!;
                    }
                    if (root.TryGetProperty("selectFromHead", out var stampEl)
                        && stampEl.ValueKind != JsonValueKind.Null
                        && stampEl.ValueKind != JsonValueKind.False
                        && !(stampEl.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(stampEl.GetString())))
                        stamp = true;
                    if (root.TryGetProperty("v09b", out var v9bEl)
                        && (v9bEl.ValueKind == JsonValueKind.True || v9bEl.ValueKind == JsonValueKind.False))
                        infoV9b = v9bEl.GetBoolean();
                    else if (root.TryGetProperty("engine", out var engEl)
                        && engEl.ValueKind == JsonValueKind.String)
                    {
                        var eng = engEl.GetString()?.Trim();
                        if (string.Equals(eng, "v09b", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(eng, "9b", StringComparison.OrdinalIgnoreCase))
                            infoV9b = true;
                        else if (string.Equals(eng, "beta", StringComparison.OrdinalIgnoreCase))
                            infoV9b = false;
                    }
                    if (root.TryGetProperty("highColor", out var hcEl)
                        && hcEl.ValueKind == JsonValueKind.True)
                        infoHighColor = true;
                }
            }
            catch { /* ignore bad info */ }

            var id = !string.IsNullOrWhiteSpace(infoId) ? infoId! : Sanitize(folderName);
            var select = Path.Combine(dir, "assets", "select.png");
            var charselect = Path.Combine(dir, "assets", "charselect.png");
            if (File.Exists(select))
                stamp = true;
            if (File.Exists(Path.Combine(dir, "select_from_head.ok")))
                stamp = true;

            var fighter = Directory.EnumerateFiles(dir, "*.swf")
                .Concat(Directory.EnumerateFiles(dir, "*.ssf"))
                .Where(f => !Path.GetFileName(f).StartsWith('.'))
                .OrderBy(f => f.Length)
                .FirstOrDefault() ?? "";

            var hasUi = Directory.Exists(Path.Combine(dir, "assets"))
                || File.Exists(Path.Combine(dir, "assets.swf"));
            if (!hasUi && string.IsNullOrEmpty(fighter))
                return null;

            var isV9b = infoV9b ?? (!string.IsNullOrEmpty(fighter) && DetectV9bFighter(fighter));

            return new RosterEntry
            {
                Id = id,
                DisplayName = display,
                FolderRelative = ToRel(installRoot, dir),
                SelectChipRelative = File.Exists(select) ? ToRel(installRoot, select) : "",
                CharselectChipRelative = File.Exists(charselect) ? ToRel(installRoot, charselect) : "",
                FighterRelative = string.IsNullOrEmpty(fighter) ? "" : ToRel(installRoot, fighter),
                StampPresent = stamp,
                IsEcho = isEcho,
                IsV9b = isV9b,
                HighColor = infoHighColor,
                ChipBytes = File.Exists(select) ? new FileInfo(select).Length : 0
            };
        }

        private static bool DetectV9bFighter(string fighterPath)
        {
            try
            {
                var swfBytes = SwfPackage.ToSwf(File.ReadAllBytes(fighterPath));
                return swfBytes.AsSpan().IndexOf("getChar1"u8) >= 0;
            }
            catch
            {
                return false;
            }
        }

        public static string Sanitize(string name) =>
            Regex.Replace(name ?? "", @"[^a-zA-Z0-9_]", "_");

        public static string ToRel(string installRoot, string fullPath)
        {
            var rel = Path.GetRelativePath(installRoot, fullPath);
            return rel.Replace('\\', '/');
        }
    }
}
