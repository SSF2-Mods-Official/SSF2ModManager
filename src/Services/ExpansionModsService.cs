using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    public sealed class ModSettingEntry
    {
        public string Id { get; set; } = "";
        public string Label { get; set; } = "";
        public string Type { get; set; } = "string";
        public string Value { get; set; } = "";
        /// <summary>For dropdowns: explicit options, or empty when OptionsSource fills them.</summary>
        public List<string> Options { get; set; } = new();
        /// <summary>e.g. "stages" — Manage Mods populates Options from the install.</summary>
        public string OptionsSource { get; set; } = "";
    }

    public sealed class ExpansionModEntry
    {
        public string Section { get; set; } = "";
        public string FolderPath { get; set; } = "";
        public string FolderName { get; set; } = "";
        public string Name { get; set; } = "";
        public string Creator { get; set; } = "";
        public string Type { get; set; } = "";
        public string Description { get; set; } = "";
        public bool Enabled { get; set; } = true;
        /// <summary>When false, the Manage Mods UI hides the enable checkbox.</summary>
        public bool CanToggleEnabled { get; set; } = true;
        public string? PreviewPath { get; set; }
        /// <summary>GameBanana / YouTube / Steam Workshop / explicit page URL from info.json.</summary>
        public string? PageUrl { get; set; }
        /// <summary>Direct creator profile or source page URL opened when clicking the creator name.</summary>
        public string? CreatorUrl { get; set; }
        /// <summary>True when info.json / credits.txt has pack art credits.</summary>
        public bool HasCredits { get; set; }
        public List<ModSettingEntry> Settings { get; set; } = new();
        /// <summary>Parent character id when this folder is an alt. Empty for a normal character.</summary>
        public string? AltOf { get; set; }
        /// <summary>Id stored in info.json, or the folder name. The Alt dropdown writes this.</summary>
        public string CharacterKey { get; set; } = "";
        /// <summary>Source engine for ported stages/characters (e.g. "Crusade", "RivalsOfAether").</summary>
        public string PortedFrom { get; set; } = "";
        /// <summary>Folder creation timestamp (UTC) used for Newest/Oldest sorting.</summary>
        public DateTime InstalledUtc { get; set; }
    }

    /// <summary>
    /// Reads and writes expansions/*/info.json for the Manage Mods window.
    /// enabled:false is what the game checks so a pack does not load.
    /// </summary>
    public static class ExpansionModsService
    {
        private static readonly HashSet<string> SkipNames = new(StringComparer.OrdinalIgnoreCase)
        {
            "decompiled", "resources", "_template"
        };

        private static readonly HashSet<string> SkipSections = new(StringComparer.OrdinalIgnoreCase)
        {
            "engine", "ssf2mm"
        };

        private static readonly Dictionary<string, string> DisplayNames = new(StringComparer.OrdinalIgnoreCase)
        {
            ["controller_profiles"] = "Controller profiles + nametags",
            ["cpu_nametag"] = "CPU Nametag",
            ["css_sprite_preview"] = "CSS Sprite Preview",
            ["center_player_hud"] = "Center Player HUDs",
            ["debug"] = "Debug Tools",
            ["expansions"] = "Expansions",
            ["ice_climbers_mode"] = "Ice Climber Mode",
            ["manager_bridge"] = "Manager Bridge",
            ["menu_background"] = "Menu Background",
            ["menu_editor"] = "Menu Editor",
            ["camera_background"] = "Camera Background",
            ["mod_menu"] = "Mod Menu",
            ["music_player"] = "Music Player",
            ["palette_maker"] = "Palette Maker",
            ["rumble"] = "Controller Rumble",
            ["tug_of_war"] = "Stock Steal (Tug of War)",
            ["window_scale"] = "Window Scale Hotkeys"
        };

        public static string ExpansionsRoot(string shellRoot) =>
            Path.Combine(shellRoot, "expansions");

        [ThreadStatic] private static Dictionary<string, int>? PageIds;
        [ThreadStatic] private static Dictionary<string, string>? ArchiveIds;

        private static int? PageIdFromLoadIndex(string? kind, string folderName)
        {
            if (PageIds == null || string.IsNullOrWhiteSpace(kind))
                return null;
            return PageIds.TryGetValue(kind + "\n" + folderName, out var id) ? id : null;
        }

        private static Dictionary<string, int> BuildPageIndex(string shellRoot)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var entry in GameBananaInstalls.List(shellRoot, requireExisting: false))
            {
                foreach (var slice in entry.Files)
                {
                    foreach (var item in slice.Items)
                        map.TryAdd(item.Kind + "\n" + item.Id, entry.ModId);
                }
            }
            return map;
        }

        private static Dictionary<string, string> BuildArchiveIndex(string shellRoot)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var path = ArchiveInstalls.PathFor(shellRoot);
            if (!File.Exists(path))
                return map;
            JObject doc;
            try { doc = JObject.Parse(File.ReadAllText(path)); }
            catch { return map; }
            if (doc["mods"] is not JObject mods)
                return map;
            foreach (var prop in mods.Properties())
            {
                foreach (var row in (prop.Value["items"] as JArray)?.OfType<JObject>() ?? Enumerable.Empty<JObject>())
                {
                    var id = (string?)row["id"];
                    var kind = (string?)row["kind"];
                    if (!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(kind))
                        map.TryAdd(kind + "\n" + id, prop.Name);
                }
            }
            return map;
        }

        public static List<(string Section, List<ExpansionModEntry> Mods)> Load(string shellRoot)
        {
            // Do not ApplyAll normalize here — SWF reads/renames per pack soft-freeze Manage Mods.
            // Normalize runs at import / prepare (CharacterFolderNormalize / StageFolderNormalize).
            PageIds = BuildPageIndex(shellRoot);
            ArchiveIds = BuildArchiveIndex(shellRoot);
            try
            {
                return LoadSections(shellRoot);
            }
            finally
            {
                PageIds = null;
                ArchiveIds = null;
            }
        }

        private static List<(string Section, List<ExpansionModEntry> Mods)> LoadSections(string shellRoot)
        {
            var root = ExpansionsRoot(shellRoot);
            var sections = new List<(string, List<ExpansionModEntry>)>();
            if (!Directory.Exists(root) && !Directory.Exists(ShellWorkspaceService.Ssf2mmDirectory(shellRoot)))
                return sections;

            var toggleMods = new List<ExpansionModEntry>();
            var essentials = new List<ExpansionModEntry>();
            var characters = new List<ExpansionModEntry>();
            var sounds = new List<ExpansionModEntry>();
            var stages = new List<ExpansionModEntry>();
            var buddies = new List<ExpansionModEntry>();
            var events = new List<ExpansionModEntry>();

            // Toggleable packs: expansions/mods/<id>/ with mod.json (or info.json fallback).
            CollectPackFolder(Path.Combine(root, "mods"), "mods", essentials: false, toggleMods, essentials);
            CollectSongPacks(Path.Combine(root, "songs", "packs"), sounds);
            CollectContentFolder(Path.Combine(root, "stages"), "stages", stages);
            CollectBuddies(Path.Combine(root, "buddies"), buddies);
            CollectContentFolder(Path.Combine(root, "events"), "events", events);
            // Always-on boot packs: flat SWFs listed in data/ssf2mm/index.json.
            CollectFlatBuiltIns(Path.Combine(shellRoot, "data", "ssf2mm"), essentials);
            // Older trees still have data/ssf2mm/<id>/mod.json.
            CollectPackFolder(Path.Combine(shellRoot, "data", "ssf2mm"), "essentials", essentials: true, toggleMods, essentials);
            // Characters: only real packs (assets.swf), never nested folder groups.
            CollectCharacters(Path.Combine(root, "character"), characters);

            if (toggleMods.Count > 0)
                sections.Add(("Mods", toggleMods.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList()));
            sections.Add(("Characters", ManageCharacterList.OrderUnderParents(characters)));
            var alts = CollectAlts(shellRoot);
            if (alts.Count > 0)
                sections.Add(("Voice Alts", alts));
            sections.Add(("Sounds", sounds.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList()));
            sections.Add(("Stages", stages.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList()));
            sections.Add(("Buddies", buddies.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList()));
            sections.Add(("Events", events.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList()));
            if (essentials.Count > 0)
                sections.Add(("Essentials", essentials.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList()));
            sections.Add(("Intros", CollectIntros(shellRoot)));

            // Credits rewrite walks every pack again — do it off the UI open path.
            _ = System.Threading.Tasks.Task.Run(() =>
            {
                try { CreditsService.Update(shellRoot); }
                catch { /* ignore */ }
            });
            DebugLogger.Log(
                $"[manage_mods] load chars={characters.Count} stages={stages.Count} alts={alts.Count} " +
                $"mods={toggleMods.Count} sounds={sounds.Count}");
            return sections;
        }

        private static void CollectBuddies(string folder, List<ExpansionModEntry> target)
        {
            if (!Directory.Exists(folder))
                return;
            foreach (var dir in Directory.GetDirectories(folder))
            {
                var folderName = Path.GetFileName(dir);
                if (SkipNames.Contains(folderName))
                    continue;
                var buddyJson = Path.Combine(dir, "buddy.json");
                if (!File.Exists(buddyJson))
                    continue;
                JObject obj;
                try { obj = JObject.Parse(File.ReadAllText(buddyJson)); }
                catch { obj = new JObject(); }
                var name = obj["name"]?.ToString()?.Trim();
                if (string.IsNullOrWhiteSpace(name))
                    name = folderName;
                var creator = obj["author"]?.ToString()?.Trim() ?? obj["creator"]?.ToString()?.Trim() ?? "";
                var movement = obj["movement"]?.ToString()?.Trim() ?? "ground";
                var moveLabel = movement.ToLowerInvariant() switch
                {
                    "float" => "Floating buddy",
                    "background" => "Background buddy",
                    _ => "Ground buddy"
                };
                var iconPath = Path.Combine(dir, "icon.png");
                target.Add(new ExpansionModEntry
                {
                    Section = "buddies",
                    FolderPath = dir,
                    FolderName = folderName,
                    Name = name,
                    Creator = creator,
                    Type = "Buddy",
                    Description = moveLabel,
                    Enabled = true,
                    CanToggleEnabled = false,
                    PreviewPath = File.Exists(iconPath) ? iconPath : null
                });
            }
        }

        /// <summary>Alts from character-folder info.json (alts=) plus legacy alts.json.</summary>
        private static List<ExpansionModEntry> CollectAlts(string shellRoot)
        {
            var list = new List<ExpansionModEntry>();
            foreach (var group in CharacterAltsService.List(shellRoot).GroupBy(a => a.CharacterId, StringComparer.OrdinalIgnoreCase))
            {
                var n = 0;
                foreach (var alt in group)
                {
                    if (string.Equals(alt.AltKind, CharacterAltsService.AltKindEcho, StringComparison.OrdinalIgnoreCase))
                        continue;
                    n++;
                    var scopeNote = string.Equals(alt.Scope, "costume", StringComparison.OrdinalIgnoreCase)
                        ? " Tied to costume " + (alt.Costume ?? -1) + " (auto when that costume is selected)."
                        : " Press jump on Character Select to switch to this alt.";
                    var kindLabel = string.Equals(alt.AltKind, CharacterAltsService.AltKindFull, StringComparison.OrdinalIgnoreCase)
                        ? "Full alt"
                        : "Voice alt";
                    list.Add(new ExpansionModEntry
                    {
                        Section = "alts",
                        FolderPath = alt.Folder,
                        FolderName = Path.GetFileName(alt.Folder),
                        Name = string.IsNullOrWhiteSpace(alt.Name) ? $"{alt.CharacterId} Alt {n}" : alt.Name!,
                        Type = "Alt of " + alt.CharacterId,
                        Description = kindLabel + " for " + alt.CharacterId + "." + scopeNote
                            + (alt.GameBananaId > 0 ? " GameBanana " + alt.GameBananaId + "." : ""),
                        CanToggleEnabled = false,
                        Enabled = true
                    });
                }
            }
            return list.OrderBy(m => m.Type, StringComparer.OrdinalIgnoreCase).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static List<ExpansionModEntry> CollectIntros(string shellRoot)
        {
            var list = new List<ExpansionModEntry>();
            foreach (var intro in ShellConfigureLaunchService.ListIntroFiles(shellRoot))
            {
                list.Add(new ExpansionModEntry
                {
                    Section = "intros",
                    FolderPath = intro.Path,
                    FolderName = intro.Id,
                    Name = string.IsNullOrWhiteSpace(intro.Label) ? intro.Id : intro.Label,
                    Type = "Intro",
                    CanToggleEnabled = false,
                    Enabled = true
                });
            }
            return list;
        }

        private static void CollectPackFolder(
            string sectionDir,
            string section,
            bool essentials,
            List<ExpansionModEntry> toggleMods,
            List<ExpansionModEntry> essentialsList)
        {
            if (!Directory.Exists(sectionDir))
                return;
            foreach (var folder in Directory.GetDirectories(sectionDir)
                         .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_') || SkipNames.Contains(name))
                    continue;
                // Nested folders / XP slot groups without a pack marker are ignored.
                if (!IsModPackFolder(folder))
                    continue;
                var entry = EnsureInfo(folder, section, forceEssential: essentials);
                if (essentials || !entry.CanToggleEnabled)
                    essentialsList.Add(entry);
                else
                    toggleMods.Add(entry);
            }
        }

        private static void CollectFlatBuiltIns(string ssf2mm, List<ExpansionModEntry> essentialsList)
        {
            var indexPath = Path.Combine(ssf2mm, "index.json");
            if (!File.Exists(indexPath))
                return;
            JObject index;
            try { index = JObject.Parse(File.ReadAllText(indexPath)); }
            catch { return; }
            if (index["Mods"] is not JArray mods)
                return;
            var seen = new HashSet<string>(essentialsList.Select(m => m.FolderName), StringComparer.OrdinalIgnoreCase);
            foreach (var token in mods)
            {
                if (token is not JObject row)
                    continue;
                var id = row["id"]?.ToString() ?? "";
                var swf = row["swf"]?.ToString();
                if (id.Length == 0 || string.IsNullOrWhiteSpace(swf) || seen.Contains(id))
                    continue;
                if (!File.Exists(Path.Combine(ssf2mm, swf)))
                    continue;
                essentialsList.Add(BuiltInEntry(ssf2mm, row, id));
                seen.Add(id);
            }
        }

        private static void CollectSongPacks(string packsDir, List<ExpansionModEntry> toggleMods)
        {
            if (!Directory.Exists(packsDir))
                return;
            foreach (var folder in Directory.GetDirectories(packsDir)
                         .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_'))
                    continue;
                if (!File.Exists(Path.Combine(folder, "list.json")))
                    continue;
                toggleMods.Add(EnsureInfo(folder, "music", forceEssential: false));
            }
        }

        private static readonly object CreditsTimerLock = new();
        private static System.Threading.Timer? _creditsTimer;
        private static string? _pendingCreditsShell;

        private static void ScheduleCreditsUpdate(string? shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return;
            lock (CreditsTimerLock)
            {
                _pendingCreditsShell = shellRoot;
                _creditsTimer ??= new System.Threading.Timer(_ =>
                {
                    string? root;
                    lock (CreditsTimerLock)
                    {
                        root = _pendingCreditsShell;
                        _pendingCreditsShell = null;
                    }
                    if (!string.IsNullOrWhiteSpace(root))
                    {
                        try { CreditsService.Update(root); } catch { }
                    }
                }, null, Timeout.Infinite, Timeout.Infinite);
                _creditsTimer.Change(400, Timeout.Infinite);
            }
        }

        private static void CollectContentFolder(string dir, string section, List<ExpansionModEntry> into)
        {
            if (!Directory.Exists(dir))
                return;
            foreach (var folder in Directory.GetDirectories(dir)
                         .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_') || SkipNames.Contains(name))
                    continue;
                var hasInfo = File.Exists(Path.Combine(folder, "info.json"));
                if (!hasInfo && !Directory.EnumerateFiles(folder, "*.swf").Any())
                    continue;
                into.Add(EnsureInfo(folder, section, forceEssential: false));
            }
        }

        private static void CollectCharacters(string characterRoot, List<ExpansionModEntry> characters)
        {
            if (!Directory.Exists(characterRoot))
                return;
            foreach (var folder in Directory.GetDirectories(characterRoot)
                         .OrderBy(d => Path.GetFileName(d), StringComparer.OrdinalIgnoreCase))
            {
                var name = Path.GetFileName(folder);
                if (name.StartsWith('.') || name.StartsWith('_') || SkipNames.Contains(name))
                    continue;
                if (!IsCharacterPackFolder(folder))
                    continue;
                characters.Add(EnsureInfo(folder, "character", forceEssential: false));
            }
        }

        private static bool IsModPackFolder(string folder) =>
            File.Exists(Path.Combine(folder, "mod.json"))
            || File.Exists(Path.Combine(folder, "mod.swf"));

        private static bool IsCharacterPackFolder(string folder)
        {
            if (File.Exists(Path.Combine(folder, "info.json"))
                || Directory.Exists(Path.Combine(folder, "assets")))
                return true;
            return Directory.GetFiles(folder, "*.ssf").Length > 0
            || Directory.GetFiles(folder, "*.swf")
                .Any(f =>
                {
                    var name = Path.GetFileName(f);
                    return !name.Equals("assets.swf", StringComparison.OrdinalIgnoreCase)
                        && !name.StartsWith("assets_", StringComparison.OrdinalIgnoreCase);
                });
        }

        private static string? AltParent(JObject info)
        {
            var parent = info["alts"]?.ToString()?.Trim();
            return string.IsNullOrWhiteSpace(parent) ? null : parent;
        }

        private static string CharacterKeyOf(JObject info, string folderName)
        {
            var id = info["id"]?.ToString()?.Trim();
            return string.IsNullOrWhiteSpace(id) ? folderName : id;
        }

        public static void Save(ExpansionModEntry entry)
        {
            var builtIn = entry.Section.Equals("essentials", StringComparison.OrdinalIgnoreCase);
            var indexPath = Path.Combine(entry.FolderPath, "index.json");
            if (builtIn && File.Exists(indexPath) && !File.Exists(Path.Combine(entry.FolderPath, "mod.json")))
            {
                SaveBuiltInIndex(entry, indexPath);
                return;
            }
            var path = Path.Combine(entry.FolderPath, builtIn ? "mod.json" : "info.json");
            JObject obj;
            if (File.Exists(path))
            {
                try { obj = JObject.Parse(File.ReadAllText(path)); }
                catch { obj = new JObject(); }
            }
            else obj = new JObject();

            if (!entry.CanToggleEnabled)
                entry.Enabled = true;
            if (!builtIn)
            {
                obj["name"] = entry.Name;
                obj["creator"] = entry.Creator;
                obj["type"] = entry.Type;
                obj["description"] = entry.Description;
                obj["enabled"] = entry.Enabled;
            }
            var settings = new JArray();
            foreach (var s in entry.Settings)
            {
                var row = new JObject
                {
                    ["id"] = s.Id,
                    ["label"] = s.Label,
                    ["type"] = s.Type,
                    ["value"] = s.Value
                };
                if (!string.IsNullOrWhiteSpace(s.OptionsSource))
                    row["optionsSource"] = s.OptionsSource;
                if (s.Options is { Count: > 0 })
                    row["options"] = new JArray(s.Options);
                settings.Add(row);
            }
            if (!builtIn || settings.Count > 0 || obj["settings"] != null)
                obj["settings"] = settings;
            File.WriteAllText(path, obj.ToString(Newtonsoft.Json.Formatting.Indented));
            var shellRoot = ShellRootFromPack(entry.FolderPath);
            if (!string.IsNullOrWhiteSpace(shellRoot)
                && entry.Section.Equals("character", StringComparison.OrdinalIgnoreCase))
            {
                try { RosterScale.RosterIndexService.RebuildFromFolders(shellRoot); } catch { }
                if (entry.Enabled)
                {
                    var charId = !string.IsNullOrWhiteSpace(entry.CharacterKey)
                        ? entry.CharacterKey
                        : (obj["id"]?.ToString() ?? entry.FolderName);
                    if (!string.IsNullOrWhiteSpace(charId))
                    {
                        try { OneClickReceive.QueueCssPendingCharacter(shellRoot, null, charId); } catch { }
                    }
                }
            }
            ScheduleCreditsUpdate(shellRoot);
        }

        public static void Delete(ExpansionModEntry entry)
        {
            if (entry.Section.Equals("buddies", StringComparison.OrdinalIgnoreCase))
            {
                if (Directory.Exists(entry.FolderPath))
                    Directory.Delete(entry.FolderPath, recursive: true);
                var expansionsDir = Path.GetDirectoryName(Path.GetDirectoryName(entry.FolderPath));
                var activePath = expansionsDir != null ? Path.Combine(expansionsDir, "user", "buddies.json") : null;
                if (activePath != null && File.Exists(activePath))
                {
                    try
                    {
                        var doc = JObject.Parse(File.ReadAllText(activePath));
                        if (string.Equals(doc["active"]?.ToString(), entry.FolderName, StringComparison.OrdinalIgnoreCase))
                        {
                            doc["active"] = "";
                            File.WriteAllText(activePath, doc.ToString(Newtonsoft.Json.Formatting.Indented));
                        }
                    }
                    catch { }
                }
                return;
            }
            if (entry.Section.Equals("alts", StringComparison.OrdinalIgnoreCase))
            {
                var expansions = entry.FolderPath;
                while (!string.IsNullOrEmpty(expansions) && !Path.GetFileName(expansions).Equals("expansions", StringComparison.OrdinalIgnoreCase))
                    expansions = Path.GetDirectoryName(expansions);
                if (string.IsNullOrEmpty(expansions))
                    throw new InvalidOperationException("Could not find the Shell folder for this alt.");
                CharacterAltsService.Remove(Path.GetDirectoryName(expansions)!, entry.FolderPath);
                return;
            }
            var root = ShellRootFromPack(entry.FolderPath);
            if (!string.IsNullOrWhiteSpace(root))
            {
                try
                {
                    var ids = new List<string> { entry.FolderName };
                    var infoPath = Path.Combine(entry.FolderPath, "info.json");
                    if (File.Exists(infoPath))
                    {
                        var infoId = JObject.Parse(File.ReadAllText(infoPath))["id"]?.ToString();
                        if (!string.IsNullOrWhiteSpace(infoId))
                            ids.Add(infoId);
                    }
                    var path = MappingsEditService.GetPlaintextPath(root);
                    if (File.Exists(path))
                    {
                        var doc = JObject.Parse(File.ReadAllText(path));
                        // Also match any mapped entry whose "file" points inside this deleted folder
                        // (e.g. when the mapped key differs from FolderName and info.json lacked "id").
                        var folderToken = "/" + entry.FolderName + "/";
                        foreach (var secName in new[] { "character", "character_9b", "stage" })
                        {
                            if (doc[secName] is not JObject sec) continue;
                            foreach (var prop in sec.Properties())
                            {
                                var fileVal = (prop.Value as JObject)?["file"]?.ToString()?.Replace('\\', '/') ?? "";
                                if (fileVal.IndexOf(folderToken, StringComparison.OrdinalIgnoreCase) >= 0)
                                    ids.Add(prop.Name);
                            }
                        }
                        MappingsEditService.RemoveMappedIds(doc, ids);
                        File.Copy(path, path + ".bak", overwrite: true);
                        File.WriteAllText(path, doc.ToString(Newtonsoft.Json.Formatting.Indented));
                    }
                }
                catch { }
            }
            if (Directory.Exists(entry.FolderPath))
                Directory.Delete(entry.FolderPath, recursive: true);
            if (!string.IsNullOrWhiteSpace(root))
            {
                if (entry.Section.Equals("character", StringComparison.OrdinalIgnoreCase))
                {
                    try { RosterScale.RosterIndexService.RebuildFromFolders(root); } catch { }
                }
                ScheduleCreditsUpdate(root);
            }
        }

        private static string? ShellRootFromPack(string packFolder)
        {
            try
            {
                var dir = packFolder;
                while (!string.IsNullOrEmpty(dir))
                {
                    if (string.Equals(Path.GetFileName(dir), "expansions", StringComparison.OrdinalIgnoreCase))
                        return Path.GetDirectoryName(dir);
                    dir = Path.GetDirectoryName(dir);
                }
                return null;
            }
            catch
            {
                return null;
            }
        }

        private static ExpansionModEntry EnsureInfo(string folder, string section, bool forceEssential)
        {
            var infoPath = Path.Combine(folder, "info.json");
            var modPath = Path.Combine(folder, "mod.json");
            JObject? mod = null;
            if (!section.Equals("character", StringComparison.OrdinalIgnoreCase) && File.Exists(modPath))
            {
                try { mod = JObject.Parse(File.ReadAllText(modPath)); }
                catch { mod = null; }
            }

            if (section.Equals("essentials", StringComparison.OrdinalIgnoreCase))
                return BuiltInEntry(folder, mod ?? new JObject());

            JObject info;
            if (File.Exists(infoPath))
            {
                try { info = JObject.Parse(File.ReadAllText(infoPath)); }
                catch { info = new JObject(); }
            }
            else info = new JObject();

            var folderName = Path.GetFileName(folder);
            var isCharacter = section.Equals("character", StringComparison.OrdinalIgnoreCase);
            var isShellPack = section.Equals("mods", StringComparison.OrdinalIgnoreCase)
                              || section.Equals("essentials", StringComparison.OrdinalIgnoreCase);
            var alwaysOn = forceEssential || section.Equals("essentials", StringComparison.OrdinalIgnoreCase);

            if (DisplayNames.TryGetValue(folderName, out var displayName))
            {
                if (!string.Equals(info["name"]?.ToString(), displayName, StringComparison.Ordinal))
                    info["name"] = displayName;
            }
            else if (info["name"] == null || string.IsNullOrWhiteSpace(info["name"]?.ToString()))
                info["name"] = mod?["name"]?.ToString() ?? folderName;

            if (isShellPack)
            {
                if (!string.Equals(info["creator"]?.ToString(), "SSF2 Mod Manager", StringComparison.Ordinal))
                    info["creator"] = "SSF2 Mod Manager";
            }
            else if (info["creator"] == null)
                info["creator"] = mod?["author"]?.ToString() ?? mod?["creator"]?.ToString() ?? "";

            if (info["type"] == null || string.IsNullOrWhiteSpace(info["type"]?.ToString()))
                info["type"] = TypeFor(section, mod);
            if (info["description"] == null)
                info["description"] = mod?["description"]?.ToString() ?? "";

            if (alwaysOn)
            {
                if (info["enabled"]?.Value<bool?>() != true)
                    info["enabled"] = true;
            }
            else if (info["enabled"] == null)
                info["enabled"] = true;

            // Do not write info.json or stat preview files while listing. Open stays on the UI thread.
            string? preview = null;
            if (isCharacter)
                preview = null;
            else if (section.Equals("stages", StringComparison.OrdinalIgnoreCase))
            {
                var stagePreview = Path.Combine(folder, "stagepreview.png");
                if (File.Exists(stagePreview) && new FileInfo(stagePreview).Length > 64)
                    preview = stagePreview;
            }
            if (string.IsNullOrWhiteSpace(preview))
            {
                var modPng = Path.Combine(folder, "mod.png");
                if (File.Exists(modPng))
                    preview = modPng;
            }

            var rawCreator = info["originalAuthor"]?.ToString()?.Trim();
            if (string.IsNullOrWhiteSpace(rawCreator))
                rawCreator = info["creator"]?.ToString()?.Trim() ?? "";
            var displayCreator = RoaWorkshopSearchService.TryGetCachedSteamName(rawCreator) ?? rawCreator;
            var pageUrl = ResolvePageUrl(ShellRootFromPack(folder) ?? "", section, folderName, info);
            var creatorUrl = RoaWorkshopSearchService.IsSteamId64(rawCreator)
                ? RoaWorkshopSearchService.SteamWorkshopCreatorUrl(rawCreator)
                : pageUrl;

            return new ExpansionModEntry
            {
                Section = section,
                FolderPath = folder,
                FolderName = folderName,
                Name = info["name"]?.ToString() ?? folderName,
                Creator = displayCreator,
                Type = info["type"]?.ToString() ?? section,
                Description = info["description"]?.ToString() ?? "",
                Enabled = info["enabled"]?.Value<bool?>() ?? true,
                CanToggleEnabled = !alwaysOn,
                PreviewPath = preview,
                PageUrl = pageUrl,
                CreatorUrl = creatorUrl,
                HasCredits = ExpansionPackCredits.HasCredits(info),
                Settings = ReadSettings(info["settings"] as JArray),
                AltOf = AltParent(info),
                CharacterKey = CharacterKeyOf(info, folderName),
                PortedFrom = info["portedFrom"]?.ToString()?.Trim() ?? ""
            };
        }

        /// <summary>GameBanana id, explicit page/url, Steam Workshop id, or YouTube id from info.json.</summary>
        public static string? PageUrlFromInfo(JObject info)
        {
            var explicitUrl = (info["page"] ?? info["sourceUrl"] ?? info["url"] ?? info["download"])?.ToString()?.Trim();
            if (!string.IsNullOrWhiteSpace(explicitUrl)
                && (explicitUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    || explicitUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)))
                return explicitUrl;
            var wid = info["roaWorkshopId"]?.ToString()?.Trim();
            if (!string.IsNullOrWhiteSpace(wid))
                return PortedContentService.SteamWorkshopUrl(wid);
            var gb = info["gamebanana"];
            if (gb != null && int.TryParse(gb.ToString(), out var modId) && modId > 0)
                return "https://gamebanana.com/mods/" + modId.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var yt = (info["youtube"] ?? info["youtubeId"])?.ToString()?.Trim();
            if (!string.IsNullOrWhiteSpace(yt))
            {
                if (yt.StartsWith("http://", StringComparison.OrdinalIgnoreCase)
                    || yt.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                    return yt;
                return "https://youtu.be/" + yt;
            }
            return null;
        }

        /// <summary>
        /// Page URL from info.json, else install records for this folder id.
        /// Character section → OneClickKind.Character; stages → Stage.
        /// </summary>
        public static string? ResolvePageUrl(string shellRoot, string section, string folderName, JObject info)
        {
            var fromInfo = PageUrlFromInfo(info);
            if (!string.IsNullOrWhiteSpace(fromInfo))
                return fromInfo;
            var kind = section.Equals("character", StringComparison.OrdinalIgnoreCase)
                ? nameof(OneClickKind.Character)
                : section.Equals("stages", StringComparison.OrdinalIgnoreCase)
                    ? nameof(OneClickKind.Stage)
                    : null;
            // Load already indexed install records once. A miss must not scan them again per folder.
            if (PageIds != null)
            {
                var indexed = PageIdFromLoadIndex(kind, folderName);
                if (indexed is > 0)
                    return "https://gamebanana.com/mods/" + indexed.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                if (ArchiveIds != null
                    && !string.IsNullOrWhiteSpace(kind)
                    && ArchiveIds.TryGetValue(kind + "\n" + folderName, out var indexedArchive))
                    return "https://youtu.be/" + indexedArchive;
                return null;
            }
            var gb = PageIdFromLoadIndex(kind, folderName)
                ?? GameBananaInstalls.TryFindModIdForItem(shellRoot, kind, folderName);
            if (gb is > 0)
                return "https://gamebanana.com/mods/" + gb.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            var archiveId = ArchiveInstalls.TryFindArchiveIdForItem(shellRoot, kind, folderName);
            if (!string.IsNullOrWhiteSpace(archiveId))
                return "https://youtu.be/" + archiveId;
            return null;
        }

        /// <summary>Display line: <c>Name by Author</c>, or just Name when author is empty.</summary>
        public static string FormatNameByAuthor(string name, string? creator)
        {
            var n = string.IsNullOrWhiteSpace(name) ? "" : name.Trim();
            var a = string.IsNullOrWhiteSpace(creator) ? "" : creator.Trim();
            if (n.Length == 0)
                return a;
            if (a.Length == 0)
                return n;
            return n + " by " + a;
        }

        /// <summary>
        /// Built-in packs in data/ssf2mm are always on. Settings live on the index.json Mods row.
        /// </summary>
        private static void SaveBuiltInIndex(ExpansionModEntry entry, string indexPath)
        {
            JObject index;
            try { index = JObject.Parse(File.ReadAllText(indexPath)); }
            catch { index = new JObject(); }
            if (index["Mods"] is not JArray mods)
            {
                mods = new JArray();
                index["Mods"] = mods;
            }
            JObject? row = null;
            foreach (var token in mods)
            {
                if (token is JObject o && string.Equals(o["id"]?.ToString(), entry.FolderName, StringComparison.OrdinalIgnoreCase))
                {
                    row = o;
                    break;
                }
            }
            if (row == null)
            {
                row = new JObject { ["id"] = entry.FolderName };
                mods.Add(row);
            }
            var settings = SettingsArray(entry);
            if (settings.Count > 0 || row["settings"] != null)
                row["settings"] = settings;
            File.WriteAllText(indexPath, index.ToString(Newtonsoft.Json.Formatting.Indented));
        }

        private static JArray SettingsArray(ExpansionModEntry entry)
        {
            var settings = new JArray();
            foreach (var s in entry.Settings)
            {
                var row = new JObject
                {
                    ["id"] = s.Id,
                    ["label"] = s.Label,
                    ["type"] = s.Type,
                    ["value"] = s.Value
                };
                if (!string.IsNullOrWhiteSpace(s.OptionsSource))
                    row["optionsSource"] = s.OptionsSource;
                if (s.Options is { Count: > 0 })
                    row["options"] = new JArray(s.Options);
                settings.Add(row);
            }
            return settings;
        }

        private static ExpansionModEntry BuiltInEntry(string folder, JObject mod) =>
            BuiltInEntry(folder, mod, Path.GetFileName(folder));

        private static ExpansionModEntry BuiltInEntry(string folder, JObject mod, string folderName)
        {
            var name = DisplayNames.TryGetValue(folderName, out var displayName)
                ? displayName
                : mod["name"]?.ToString() ?? folderName;
            var modPng = Path.Combine(folder, folderName + ".png");
            if (!File.Exists(modPng))
                modPng = Path.Combine(folder, "mod.png");
            return new ExpansionModEntry
            {
                Section = "essentials",
                FolderPath = folder,
                FolderName = folderName,
                Name = name,
                Creator = "SSF2 Mod Manager",
                Type = "Essential",
                Description = mod["description"]?.ToString() ?? "",
                Enabled = true,
                CanToggleEnabled = false,
                PreviewPath = File.Exists(modPng) ? modPng : null,
                Settings = ReadSettings(mod["settings"] as JArray)
            };
        }

        private static List<ModSettingEntry> ReadSettings(JArray? settings)
        {
            var list = new List<ModSettingEntry>();
            if (settings == null)
                return list;
            foreach (var token in settings)
            {
                if (token is not JObject row)
                    continue;
                list.Add(new ModSettingEntry
                {
                    Id = row["id"]?.ToString() ?? "",
                    Label = row["label"]?.ToString() ?? row["id"]?.ToString() ?? "Setting",
                    Type = row["type"]?.ToString() ?? "string",
                    Value = row["value"]?.ToString() ?? "",
                    OptionsSource = row["optionsSource"]?.ToString() ?? "",
                    Options = ReadOptions(row["options"] as JArray)
                });
            }
            return list;
        }

        private static List<string> ReadOptions(JArray? options)
        {
            var list = new List<string>();
            if (options == null)
                return list;
            foreach (var token in options)
            {
                var s = token?.ToString();
                if (!string.IsNullOrWhiteSpace(s))
                    list.Add(s);
            }
            return list;
        }

        private static string TypeFor(string section, JObject? mod)
        {
            if (!string.IsNullOrWhiteSpace(mod?["type"]?.ToString()))
                return mod!["type"]!.ToString();
            return section.ToLowerInvariant() switch
            {
                "mods" => "Mod",
                "essentials" => "Essential",
                "character" => "Character",
                "music" => "Music Pack",
                _ => section
            };
        }
    }

    /// <summary>
    /// One-time FFDec export of linkage <c>select</c> → <c>select.png</c> beside assets.swf.
    /// Manage Mods reads the cache on the UI thread; missing previews are filled in the background.
    /// </summary>
    public static class CharacterSelectPreviewService
    {
        public const string PreviewFileName = "select.png";
        private const string LegacyPreviewFileName = "select_preview.png";
        private static readonly SemaphoreSlim Gate = new(1, 1);

        /// <summary>
        /// Prefer <c>assets/select.png</c> (soft-extract / CSS stamp). Root <c>select.png</c> is often a tiny leftover.
        /// See Dev Wiki manage-mods.
        /// </summary>
        public static string? ResolveSelectPngPath(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return null;
            MigrateLegacyPreview(characterFolder);
            var underAssets = Path.Combine(characterFolder, "assets", PreviewFileName);
            var atRoot = Path.Combine(characterFolder, PreviewFileName);
            var assetsOk = File.Exists(underAssets) && new FileInfo(underAssets).Length > 64;
            var rootOk = File.Exists(atRoot) && new FileInfo(atRoot).Length > 64;
            if (assetsOk && rootOk)
            {
                // Soft extract chips are much larger than tiny FFDec leftovers at the folder root.
                if (new FileInfo(underAssets).Length >= new FileInfo(atRoot).Length)
                    return underAssets;
                if (File.GetLastWriteTimeUtc(atRoot) > File.GetLastWriteTimeUtc(underAssets))
                    return atRoot;
                return underAssets;
            }
            if (assetsOk)
                return underAssets;
            if (rootOk)
                return atRoot;
            return null;
        }

        /// <summary>Cached preview only (no FFDec). Safe for UI thread.</summary>
        public static string? TryGetCachedPreview(string characterFolder)
        {
            try
            {
                return ResolveSelectPngPath(characterFolder);
            }
            catch { /* ignore */ }
            return null;
        }

        public static bool NeedsExport(string characterFolder)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return false;
            var assetsSwf = Path.Combine(characterFolder, "assets.swf");
            if (!File.Exists(assetsSwf))
                return false;
            try
            {
                // Soft-extract / CSS stamp under assets/ — never overwrite with FFDec.
                var stamped = Path.Combine(characterFolder, "assets", PreviewFileName);
                if (File.Exists(stamped) && new FileInfo(stamped).Length > 64)
                    return false;
                var preview = ResolveSelectPngPath(characterFolder);
                if (preview != null
                    && File.GetLastWriteTimeUtc(preview) >= File.GetLastWriteTimeUtc(assetsSwf))
                    return false;
            }
            catch { return true; }
            return true;
        }

        public static async Task<string?> EnsurePreviewAsync(
            string characterFolder,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(characterFolder) || !Directory.Exists(characterFolder))
                return null;
            var assets = Path.Combine(characterFolder, "assets.swf");
            if (!File.Exists(assets))
                return null;

            var preview = ResolveSelectPngPath(characterFolder)
                ?? Path.Combine(characterFolder, "assets", PreviewFileName);
            try
            {
                if (File.Exists(preview)
                    && File.GetLastWriteTimeUtc(preview) >= File.GetLastWriteTimeUtc(assets)
                    && new FileInfo(preview).Length > 64)
                    return preview;

                await Gate.WaitAsync(cancellationToken).ConfigureAwait(false);
                try
                {
                    preview = ResolveSelectPngPath(characterFolder)
                        ?? Path.Combine(characterFolder, "assets", PreviewFileName);
                    // Re-check after lock (another job may have finished).
                    if (File.Exists(preview)
                        && File.GetLastWriteTimeUtc(preview) >= File.GetLastWriteTimeUtc(assets)
                        && new FileInfo(preview).Length > 64)
                        return preview;

                    Directory.CreateDirectory(Path.GetDirectoryName(preview)!);
                    if (!await TryExportSelectPngAsync(assets, preview, cancellationToken).ConfigureAwait(false))
                        return File.Exists(preview) ? preview : null;
                    return File.Exists(preview) ? preview : null;
                }
                finally
                {
                    Gate.Release();
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch
            {
                return File.Exists(preview) ? preview : null;
            }
        }

        /// <summary>
        /// Export missing/stale select.png for each folder. Invokes <paramref name="onReady"/>
        /// on the caller's sync context when provided (pass a UI dispatcher callback).
        /// </summary>
        public static async Task WarmPreviewsAsync(
            IEnumerable<string> characterFolders,
            Action<string, string>? onReady = null,
            IProgress<string>? progress = null,
            CancellationToken cancellationToken = default)
        {
            var pending = characterFolders
                .Where(NeedsExport)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            if (pending.Count == 0)
                return;

            progress?.Report($"Building {pending.Count} character preview(s)…");
            var done = 0;
            foreach (var folder in pending)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var path = await EnsurePreviewAsync(folder, cancellationToken).ConfigureAwait(false);
                done++;
                if (!string.IsNullOrWhiteSpace(path))
                    onReady?.Invoke(folder, path);
                progress?.Report($"Character previews {done}/{pending.Count}");
            }
            progress?.Report(pending.Count == 1
                ? "Character preview ready."
                : "Character previews ready.");
        }

        private static void MigrateLegacyPreview(string characterFolder)
        {
            var modern = Path.Combine(characterFolder, PreviewFileName);
            var legacy = Path.Combine(characterFolder, LegacyPreviewFileName);
            try
            {
                if (File.Exists(modern) || !File.Exists(legacy))
                    return;
                File.Copy(legacy, modern, overwrite: false);
            }
            catch { /* ignore */ }
        }

        private static async Task<bool> TryExportSelectPngAsync(
            string assetsSwf, string previewPath, CancellationToken cancellationToken)
        {
            var jpexs = new JpexsCliService();
            if (jpexs.ResolveExecutableOrBundled("") == null)
                return false;

            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-select-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var selectId = await ResolveSelectCharacterIdAsync(jpexs, assetsSwf, work, cancellationToken)
                    .ConfigureAwait(false);
                var spriteDir = Path.Combine(work, "sprite");
                Directory.CreateDirectory(spriteDir);

                // -selectid is fast; -selectclass "select" also dumps charselect etc.
                var args = selectId > 0
                    ? $"-selectid {selectId} -format sprite:png -export sprite \"{spriteDir}\" \"{assetsSwf}\""
                    : $"-selectclass select -format sprite:png -export sprite \"{spriteDir}\" \"{assetsSwf}\"";
                await jpexs.RunFfdecAsync("", args, cancellationToken, TimeSpan.FromSeconds(45))
                    .ConfigureAwait(false);

                var png = FindSelectPng(spriteDir);
                if (png == null || !File.Exists(png))
                    return false;
                File.Copy(png, previewPath, overwrite: true);
                TrimTransparentPadding(previewPath);
                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                try { Directory.Delete(work, recursive: true); } catch { /* ignore */ }
            }
        }

        private static async Task<int> ResolveSelectCharacterIdAsync(
            JpexsCliService jpexs, string assetsSwf, string work, CancellationToken cancellationToken)
        {
            try
            {
                var symDir = Path.Combine(work, "sym");
                Directory.CreateDirectory(symDir);
                await jpexs.ExportAsync("", assetsSwf, symDir, "symbolClass", cancellationToken)
                    .ConfigureAwait(false);
                var csv = Directory.GetFiles(symDir, "*.csv", SearchOption.AllDirectories).FirstOrDefault();
                if (csv == null)
                    return 0;
                foreach (Match m in Regex.Matches(
                             await File.ReadAllTextAsync(csv, cancellationToken).ConfigureAwait(false),
                             @"^\s*(?<id>\d+);""?(?<n>[^"";\r\n]+)""?\s*$",
                             RegexOptions.Multiline))
                {
                    if (string.Equals(m.Groups["n"].Value.Trim(), "select", StringComparison.Ordinal))
                        return int.Parse(m.Groups["id"].Value);
                }
            }
            catch { /* fall through */ }
            return 0;
        }

        private static string? FindSelectPng(string spriteDir)
        {
            if (!Directory.Exists(spriteDir))
                return null;
            foreach (var dir in Directory.GetDirectories(spriteDir, "*", SearchOption.AllDirectories))
            {
                var name = Path.GetFileName(dir);
                if (name.EndsWith("_select", StringComparison.OrdinalIgnoreCase)
                    && name.IndexOf("charselect", StringComparison.OrdinalIgnoreCase) < 0)
                {
                    var png = Directory.GetFiles(dir, "*.png").OrderBy(f => f).FirstOrDefault();
                    if (png != null)
                        return png;
                }
            }
            return Directory.GetFiles(spriteDir, "*.png", SearchOption.AllDirectories)
                .OrderByDescending(f => new FileInfo(f).Length)
                .FirstOrDefault();
        }

        /// <summary>
        /// FFDec select sprites often sit on a large transparent canvas — crop to opaque
        /// content so Manage Mods thumbnails fill the card.
        /// </summary>
        public static void TrimTransparentPadding(string pngPath, byte alphaThreshold = 12)
        {
            if (string.IsNullOrWhiteSpace(pngPath) || !File.Exists(pngPath))
                return;
            try
            {
                byte[] bytes = File.ReadAllBytes(pngPath);
                using var inMs = new MemoryStream(bytes);
                using var src = new System.Drawing.Bitmap(inMs);
                var w = src.Width;
                var h = src.Height;
                if (w < 2 || h < 2)
                    return;

                var minX = w;
                var minY = h;
                var maxX = -1;
                var maxY = -1;
                var bmpData = src.LockBits(
                    new System.Drawing.Rectangle(0, 0, w, h),
                    System.Drawing.Imaging.ImageLockMode.ReadOnly,
                    System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                try
                {
                    var stride = Math.Abs(bmpData.Stride);
                    var raw = new byte[stride * h];
                    System.Runtime.InteropServices.Marshal.Copy(bmpData.Scan0, raw, 0, raw.Length);
                    for (var y = 0; y < h; y++)
                    {
                        var rowOff = y * stride;
                        for (var x = 0; x < w; x++)
                        {
                            if (raw[rowOff + x * 4 + 3] <= alphaThreshold)
                                continue;
                            if (x < minX) minX = x;
                            if (y < minY) minY = y;
                            if (x > maxX) maxX = x;
                            if (y > maxY) maxY = y;
                        }
                    }
                }
                finally
                {
                    src.UnlockBits(bmpData);
                }
                if (maxX < minX || maxY < minY)
                    return;

                // Already tight enough (less than ~8% padding on any side).
                var padL = minX;
                var padT = minY;
                var padR = w - 1 - maxX;
                var padB = h - 1 - maxY;
                var maxPad = Math.Max(Math.Max(padL, padR), Math.Max(padT, padB));
                if (maxPad <= Math.Max(2, Math.Min(w, h) / 12))
                    return;

                var cw = maxX - minX + 1;
                var ch = maxY - minY + 1;
                using var cropped = src.Clone(
                    new System.Drawing.Rectangle(minX, minY, cw, ch),
                    src.PixelFormat);
                using var outMs = new MemoryStream();
                cropped.Save(outMs, System.Drawing.Imaging.ImageFormat.Png);
                File.WriteAllBytes(pngPath, outMs.ToArray());
            }
            catch { /* leave original */ }
        }
    }
}
