using System.IO;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// An alt is the whole character SWF under a character the game already has.
    /// It matches when the linkage id matches and the display name is unchanged.
    /// Costumes and PA stay on that original character. There is no voice-only kind.
    /// Manage Mods can call <see cref="CharacterAltsService.MarkAsAlt"/> to set the parent later.
    /// </summary>
    public static class CharacterAltIdentity
    {
        public sealed class Decision
        {
            public bool IsAlt { get; init; }
            /// <summary>Always <c>full</c>. A voice-only request still installs the whole SWF.</summary>
            public string Kind { get; init; } = CharacterAltsService.AltKindFull;
            public string? CostumeOwner { get; init; }
            public string? PaOwner { get; init; }
        }

        public static Decision Decide(
            string? linkage,
            string? displayName,
            string? existingLinkage,
            string? existingDisplayName,
            string existingCharacterId,
            bool requestedVoiceOnly = false)
        {
            _ = requestedVoiceOnly;
            var sameLinkage = !string.IsNullOrWhiteSpace(linkage)
                && !string.IsNullOrWhiteSpace(existingLinkage)
                && linkage.Trim().Equals(existingLinkage.Trim(), StringComparison.OrdinalIgnoreCase);
            var sameName = Shown(displayName, linkage)
                .Equals(Shown(existingDisplayName, existingLinkage), StringComparison.OrdinalIgnoreCase);
            var match = sameLinkage && sameName && !string.IsNullOrWhiteSpace(existingCharacterId);
            return new Decision
            {
                IsAlt = match,
                Kind = CharacterAltsService.AltKindFull,
                CostumeOwner = match ? existingCharacterId : null,
                PaOwner = match ? existingCharacterId : null
            };
        }

        private static readonly HashSet<string> NonRosterIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "masterhand", "crazyhand", "dummies", "dummy", "empty1", "empty2", "empty3", "random"
        };

        private static List<(string Id, string DisplayName, string? FileStem, string? PubStem, string? FolderName)> LoadKnownCharacters(
            string shellRoot,
            ISet<string>? excludeIds = null)
        {
            var map = new Dictionary<string, (string DisplayName, string? FileStem, string? PubStem, string? FolderName)>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(shellRoot))
            {
                try
                {
                    var mapPath = Path.Combine(shellRoot, "data", "misc", "mappings.json");
                    if (File.Exists(mapPath))
                    {
                        var doc = JObject.Parse(File.ReadAllText(mapPath));
                        if (doc["character"] is JObject chars)
                        {
                            foreach (var prop in chars.Properties())
                            {
                                var id = prop.Name.Trim();
                                if (string.IsNullOrWhiteSpace(id)
                                    || id.StartsWith(">>>", StringComparison.Ordinal)
                                    || NonRosterIds.Contains(id))
                                    continue;
                                var entry = prop.Value as JObject;
                                var disp = entry?["name"]?.ToString()?.Trim();
                                if (string.IsNullOrWhiteSpace(disp))
                                    disp = id;
                                var f = entry?["file"]?.ToString()?.Trim();
                                var fp = entry?["file_pub"]?.ToString()?.Trim();
                                var fStem = !string.IsNullOrWhiteSpace(f) ? Path.GetFileNameWithoutExtension(f) : null;
                                var fpStem = !string.IsNullOrWhiteSpace(fp) ? Path.GetFileNameWithoutExtension(fp) : null;
                                map[id] = (disp, fStem, fpStem, null);
                            }
                        }
                    }
                }
                catch { }
                try
                {
                    var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
                    if (Directory.Exists(charRoot))
                    {
                        foreach (var dir in Directory.GetDirectories(charRoot))
                        {
                            var folderName = Path.GetFileName(dir);
                            if (folderName.StartsWith('.') || folderName.StartsWith('_'))
                                continue;
                            if (excludeIds != null && excludeIds.Contains(folderName))
                                continue;
                            var info = ExpansionInfo.Load(dir);
                            if (CharacterAltsService.IsAltPack(info))
                                continue;
                            var id = info["id"]?.ToString()?.Trim();
                            if (string.IsNullOrWhiteSpace(id))
                                id = folderName;
                            if (NonRosterIds.Contains(id))
                                continue;
                            if (excludeIds != null && excludeIds.Contains(id))
                                continue;
                            var disp = info["name"]?.ToString()?.Trim();
                            if (string.IsNullOrWhiteSpace(disp))
                                disp = id;
                            if (!map.ContainsKey(id))
                                map[id] = (disp, null, null, folderName);
                        }
                    }
                }
                catch { }
            }
            return map
                .Select(kv => (Id: kv.Key, DisplayName: kv.Value.DisplayName, FileStem: kv.Value.FileStem, PubStem: kv.Value.PubStem, FolderName: kv.Value.FolderName))
                .OrderBy(x => x.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>Collects all identifiers belonging to <paramref name="item"/> itself (id, installed folder, info.json id) so alt suggestions never point at self.</summary>
        public static HashSet<string> CollectSelfIds(string shellRoot, OneClickItem item)
        {
            var selfIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrWhiteSpace(item.InstalledId))
                selfIds.Add(item.InstalledId!.Trim());
            if (!string.IsNullOrWhiteSpace(item.Id))
                selfIds.Add(item.Id!.Trim());
            try
            {
                var folder = OneClickReceive.ResolveKeepFolder(shellRoot, item);
                if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                {
                    var folderName = Path.GetFileName(folder);
                    if (!string.IsNullOrWhiteSpace(folderName))
                        selfIds.Add(folderName);
                    var infoId = ExpansionInfo.Load(folder)["id"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(infoId))
                        selfIds.Add(infoId!);
                }
            }
            catch { }
            return selfIds;
        }

        /// <summary>Finds a vanilla character in <c>data/misc/mappings.json</c> matching the item's source id, linkage, or DAT filename.</summary>
        public static (string Id, string DisplayName)? TryFindVanillaCharacter(string shellRoot, OneClickItem item)
        {
            var known = LoadKnownCharacters(shellRoot);
            if (known.Count == 0)
                return null;

            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void Add(string? s)
            {
                if (!string.IsNullOrWhiteSpace(s))
                    candidates.Add(s!.Trim());
            }

            Add(item.SourceCharacterId);
            Add(item.Id);
            Add(item.LinkageOverride);
            if (!string.IsNullOrWhiteSpace(item.RelativePath))
                Add(Path.GetFileNameWithoutExtension(item.RelativePath));
            if (!string.IsNullOrWhiteSpace(item.SourceRelativePath))
                Add(Path.GetFileNameWithoutExtension(item.SourceRelativePath));

            foreach (var cand in candidates)
            {
                var match = known.FirstOrDefault(v =>
                    (!string.IsNullOrWhiteSpace(v.FileStem) && v.FileStem!.Equals(cand, StringComparison.OrdinalIgnoreCase))
                    || (!string.IsNullOrWhiteSpace(v.PubStem) && v.PubStem!.Equals(cand, StringComparison.OrdinalIgnoreCase))
                    || (v.FolderName == null && CharacterFolderNormalize.IsVanillaRosterId(v.Id) && v.Id.Equals(cand, StringComparison.OrdinalIgnoreCase)));
                if (!string.IsNullOrWhiteSpace(match.Id))
                    return (match.Id, match.DisplayName);
            }
            return null;
        }

        /// <summary>All vanilla + installed non-alt expansion characters suitable as an Alt/Echo parent.</summary>
        public static List<(string Id, string DisplayName)> ListParentChoices(string shellRoot, ISet<string>? excludeIds = null) =>
            LoadKnownCharacters(shellRoot, excludeIds).Select(x => (x.Id, x.DisplayName)).ToList();

        /// <summary>True when <paramref name="parentId"/> resolves to a vanilla roster fighter or an existing non-alt expansion folder.</summary>
        public static bool ParentExists(string shellRoot, string? parentId)
        {
            if (string.IsNullOrWhiteSpace(parentId))
                return false;
            var target = parentId!.Trim();
            if (CharacterFolderNormalize.IsVanillaRosterId(target))
                return true;
            var known = LoadKnownCharacters(shellRoot);
            return known.Any(c =>
                c.Id.Equals(target, StringComparison.OrdinalIgnoreCase)
                || (!string.IsNullOrWhiteSpace(c.FileStem) && c.FileStem!.Equals(target, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(c.PubStem) && c.PubStem!.Equals(target, StringComparison.OrdinalIgnoreCase))
                || (!string.IsNullOrWhiteSpace(c.FolderName) && c.FolderName!.Equals(target, StringComparison.OrdinalIgnoreCase)));
        }

        /// <summary>
        /// Suggests a parent character and alt kind (<c>full</c> for matching vanilla/expansion linkage,
        /// <c>echo</c> for matching display name) when reviewing an imported character.
        /// </summary>
        public static (string? ParentId, string? ParentDisplayName, string SuggestedAltKind) FindSuggestedParent(
            string shellRoot,
            OneClickItem item,
            string? displayName,
            ISet<string>? excludeIds = null)
        {
            var known = LoadKnownCharacters(shellRoot, excludeIds);
            if (known.Count == 0)
                return (null, null, CharacterAltsService.AltKindFull);

            var selfIds = item.Kind == OneClickKind.Alt
                ? new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                : CollectSelfIds(shellRoot, item);

            bool IsSelf((string Id, string DisplayName, string? FileStem, string? PubStem, string? FolderName) c) =>
                selfIds.Contains(c.Id) || (!string.IsNullOrWhiteSpace(c.FolderName) && selfIds.Contains(c.FolderName!));

            // 1. Existing Alt item already carries its target parent id (only if on the roster).
            if (item.Kind == OneClickKind.Alt && !string.IsNullOrWhiteSpace(item.Id))
            {
                var found = known.FirstOrDefault(c => c.Id.Equals(item.Id!.Trim(), StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(found.Id))
                    return (found.Id, found.DisplayName, CharacterAltsService.AltKindFull);
            }

            // 2. Check source character / SWF linkage / vanilla DAT filename against known characters -> tweaked/voice alt.
            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            void AddCandidate(string? s)
            {
                if (!string.IsNullOrWhiteSpace(s))
                    candidates.Add(s!.Trim());
            }

            AddCandidate(item.SourceCharacterId);
            AddCandidate(item.Id);
            AddCandidate(item.LinkageOverride);
            if (!string.IsNullOrWhiteSpace(item.RelativePath))
                AddCandidate(Path.GetFileNameWithoutExtension(item.RelativePath));
            if (!string.IsNullOrWhiteSpace(item.SourceRelativePath))
                AddCandidate(Path.GetFileNameWithoutExtension(item.SourceRelativePath));
            try
            {
                var folder = OneClickReceive.ResolveKeepFolder(shellRoot, item);
                if (!string.IsNullOrWhiteSpace(folder) && Directory.Exists(folder))
                    AddCandidate(ExpansionInfo.Load(folder)["sourceCharacter"]?.ToString());
            }
            catch { }

            foreach (var cand in candidates)
            {
                var match = known.FirstOrDefault(v =>
                    !IsSelf(v)
                    && ((!string.IsNullOrWhiteSpace(v.FileStem) && v.FileStem!.Equals(cand, StringComparison.OrdinalIgnoreCase))
                        || (!string.IsNullOrWhiteSpace(v.PubStem) && v.PubStem!.Equals(cand, StringComparison.OrdinalIgnoreCase))
                        || (CharacterFolderNormalize.IsVanillaRosterId(v.Id) && v.Id.Equals(cand, StringComparison.OrdinalIgnoreCase))));
                if (!string.IsNullOrWhiteSpace(match.Id))
                    return (match.Id, match.DisplayName, CharacterAltsService.AltKindFull);
            }

            // 3. Matching display name against vanilla or another installed expansion character -> echo!
            var normName = (displayName ?? item.DisplayName ?? item.OriginalName ?? "").Trim();
            if (!string.IsNullOrWhiteSpace(normName) && !OneClickReceive.IsJunkDisplayName(normName))
            {
                var byName = known.FirstOrDefault(c =>
                    !IsSelf(c)
                    && c.DisplayName.Equals(normName, StringComparison.OrdinalIgnoreCase));
                if (!string.IsNullOrWhiteSpace(byName.Id))
                    return (byName.Id, byName.DisplayName, CharacterAltsService.AltKindEcho);
            }

            return (null, null, CharacterAltsService.AltKindFull);
        }

        private static string Shown(string? displayName, string? linkage)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
                return displayName.Trim();
            return (linkage ?? "").Trim();
        }
    }
}
