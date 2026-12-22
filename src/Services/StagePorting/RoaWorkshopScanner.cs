using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services.StagePorting
{
    public sealed class RoaWorkshopStageInfo
    {
        public string WorkshopId { get; init; } = "";
        public string FolderPath { get; init; } = "";
        public string Name { get; init; } = "";
        public string Author { get; init; } = "";
        public string Description { get; init; } = "";
        public string? PreviewPath { get; init; }
        public int MusicCount { get; init; }
        public bool HasAetherVariant { get; init; }
        public bool IsVanilla { get; init; }
        public bool IsAlreadyInstalled { get; set; }

        public string SuggestedId => CrusadeStageParser.SanitizeId(Name);
    }

    /// <summary>
    /// Discovers subscribed Rivals of Aether (App ID 383980) Workshop stages and local RoA stages.
    /// </summary>
    public static class RoaWorkshopScanner
    {
        public const int RoaAppId = 383980;
        public const string SteamWorkshopStagesUrl = "https://steamcommunity.com/workshop/browse/?appid=383980&requiredtags[]=Stages";

        private static readonly Regex LibraryPathRegex = new(@"""path""\s+""([^""]+)""", RegexOptions.Compiled);

        public static List<string> FindSteamLibraryRoots()
        {
            var steamRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            try
            {
                using var hkcu = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
                var p = hkcu?.GetValue("SteamPath")?.ToString();
                if (!string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                    steamRoots.Add(Path.GetFullPath(p));
            }
            catch { }

            try
            {
                using var hklm = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\WOW6432Node\Valve\Steam");
                var p = hklm?.GetValue("InstallPath")?.ToString();
                if (!string.IsNullOrWhiteSpace(p) && Directory.Exists(p))
                    steamRoots.Add(Path.GetFullPath(p));
            }
            catch { }

            foreach (var fallback in new[]
                     {
                         @"C:\Program Files (x86)\Steam",
                         @"C:\Program Files\Steam"
                     })
            {
                if (Directory.Exists(fallback))
                    steamRoots.Add(fallback);
            }

            var libraries = new HashSet<string>(steamRoots, StringComparer.OrdinalIgnoreCase);
            foreach (var root in steamRoots)
            {
                var vdf = Path.Combine(root, "steamapps", "libraryfolders.vdf");
                if (!File.Exists(vdf))
                    continue;
                foreach (var lib in ParseLibraryFoldersVdf(File.ReadAllText(vdf)))
                {
                    if (Directory.Exists(lib))
                        libraries.Add(lib);
                }
            }

            return libraries.ToList();
        }

        public static List<string> ParseLibraryFoldersVdf(string vdfText)
        {
            var list = new List<string>();
            if (string.IsNullOrWhiteSpace(vdfText))
                return list;
            foreach (Match m in LibraryPathRegex.Matches(vdfText))
            {
                var raw = m.Groups[1].Value.Replace(@"\\", @"\").Trim();
                if (!string.IsNullOrWhiteSpace(raw))
                    list.Add(raw);
            }
            return list;
        }

        public static string? FindWorkshopRoot(string? customWorkshopRoot = null)
        {
            if (!string.IsNullOrWhiteSpace(customWorkshopRoot) && Directory.Exists(customWorkshopRoot))
                return customWorkshopRoot;
            foreach (var lib in FindSteamLibraryRoots())
            {
                var ws = Path.Combine(lib, "steamapps", "workshop", "content", RoaAppId.ToString());
                if (Directory.Exists(ws))
                    return ws;
            }
            return null;
        }

        public static List<RoaWorkshopStageInfo> ScanStages(
            string? shellRoot = null,
            IEnumerable<string>? overrideWorkshopRoots = null,
            bool includeVanilla = true)
        {
            var scanRoots = new List<string>();
            if (overrideWorkshopRoots != null)
            {
                scanRoots.AddRange(overrideWorkshopRoots.Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d)));
            }
            else
            {
                foreach (var lib in FindSteamLibraryRoots())
                {
                    var ws = Path.Combine(lib, "steamapps", "workshop", "content", RoaAppId.ToString());
                    if (Directory.Exists(ws))
                        scanRoots.Add(ws);
                }

                var localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrWhiteSpace(localApp))
                {
                    var localStages = Path.Combine(localApp, "RivalsofAether", "stages");
                    if (Directory.Exists(localStages))
                        scanRoots.Add(localStages);
                }
            }

            var installedIds = LoadInstalledRoaIds(shellRoot);
            var results = new List<RoaWorkshopStageInfo>();
            var seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var root in scanRoots)
            {
                foreach (var dir in Directory.EnumerateDirectories(root))
                {
                    if (!seenDirs.Add(Path.GetFullPath(dir)))
                        continue;

                    var cfg = Path.Combine(dir, "config.ini");
                    if (!File.Exists(cfg))
                        continue;

                    var ini = RoaStageParser.ParseIni(File.ReadAllText(cfg));
                    if (!ini.TryGetValue("general", out var gen))
                        continue;
                    if (!gen.TryGetValue("type", out var itemType) || itemType.Trim() != "2")
                        continue;

                    var folderId = Path.GetFileName(dir);
                    var workshopId = gen.TryGetValue("url", out var urlId) && !string.IsNullOrWhiteSpace(urlId)
                        ? urlId.Trim()
                        : folderId;
                    var name = gen.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n)
                        ? n.Trim()
                        : folderId;
                    var author = gen.TryGetValue("author", out var a) ? a.Trim() : "";
                    var desc = gen.TryGetValue("description", out var d) ? d.Trim() : "";

                    results.Add(new RoaWorkshopStageInfo
                    {
                        WorkshopId = workshopId,
                        FolderPath = dir,
                        Name = name,
                        Author = author,
                        Description = desc,
                        PreviewPath = RoaStageParser.FindPreviewPath(dir),
                        MusicCount = RoaStageParser.CountMusicTracks(dir),
                        HasAetherVariant = RoaStageParser.HasVisualAetherVariant(dir),
                        IsAlreadyInstalled = installedIds.Contains(workshopId) || installedIds.Contains(name)
                    });
                }
            }

            return results
                .OrderBy(s => s.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        internal static HashSet<string> LoadInstalledRoaIds(string? shellRoot)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(shellRoot))
                return set;
            var stagesDir = ShellWorkspaceService.StageExpansionsDirectory(shellRoot);
            if (!Directory.Exists(stagesDir))
                return set;
            foreach (var dir in Directory.GetDirectories(stagesDir))
            {
                var infoPath = Path.Combine(dir, "info.json");
                if (!File.Exists(infoPath))
                    continue;
                try
                {
                    var obj = JObject.Parse(File.ReadAllText(infoPath));
                    var wsId = obj["roaWorkshopId"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(wsId))
                        set.Add(wsId);
                    var name = obj["name"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(name) && obj["portedFrom"]?.ToString() == "RivalsOfAether")
                        set.Add(name);
                }
                catch { }
            }
            return set;
        }
    }
}
