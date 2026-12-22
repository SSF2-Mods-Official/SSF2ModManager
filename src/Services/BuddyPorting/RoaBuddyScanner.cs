using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services.BuddyPorting
{
    public sealed class RoaWorkshopBuddyInfo
    {
        public string WorkshopId { get; init; } = "";
        public string FolderPath { get; init; } = "";
        public string Name { get; init; } = "";
        public string Author { get; init; } = "";
        public string Description { get; init; } = "";
        public string? PreviewPath { get; init; }
        public bool IsAlreadyInstalled { get; set; }

        public string SuggestedId => CrusadeStageParser.SanitizeId(Name);
    }

    /// <summary>
    /// Discovers subscribed Rivals of Aether (App ID 383980) Workshop buddies (type="1" in config.ini).
    /// </summary>
    public static class RoaBuddyScanner
    {
        public const string SteamWorkshopBuddiesUrl =
            "https://steamcommunity.com/workshop/browse/?appid=383980&requiredtags[]=Buddy";

        public static List<RoaWorkshopBuddyInfo> ScanBuddies(string shellRoot)
        {
            var results = new List<RoaWorkshopBuddyInfo>();
            var seenIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var buddiesRoot = string.IsNullOrWhiteSpace(shellRoot)
                ? ""
                : Path.Combine(shellRoot, "expansions", "buddies");

            foreach (var lib in RoaWorkshopScanner.FindSteamLibraryRoots())
            {
                var contentDir = Path.Combine(lib, "steamapps", "workshop", "content", RoaWorkshopScanner.RoaAppId.ToString());
                if (!Directory.Exists(contentDir))
                    continue;

                foreach (var modDir in Directory.GetDirectories(contentDir))
                {
                    var workshopId = Path.GetFileName(modDir);
                    if (!seenIds.Add(workshopId))
                        continue;

                    var info = TryReadBasicBuddy(modDir, workshopId, buddiesRoot);
                    if (info != null)
                        results.Add(info);
                }
            }

            return results
                .OrderBy(b => b.IsAlreadyInstalled ? 1 : 0)
                .ThenBy(b => b.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static RoaWorkshopBuddyInfo? TryReadBasicBuddy(string modDir, string workshopId = "", string? buddiesRoot = null)
        {
            var configPath = Path.Combine(modDir, "config.ini");
            if (!File.Exists(configPath))
                return null;

            var ini = ParseGeneralIni(File.ReadAllText(configPath));
            if (!ini.TryGetValue("type", out var typeVal) || typeVal.Trim() != "1")
                return null;

            var spritesDir = Path.Combine(modDir, "sprites");
            if (!Directory.Exists(spritesDir))
                return null;

            // Basic RoA buddies only: must have idle_strip*.png, no advanced draw/user_event scripts, and <= 4 KB total GML
            if (Directory.GetFiles(spritesDir, "idle_strip*.png").Length == 0)
                return null;

            var scriptsDir = Path.Combine(modDir, "scripts");
            if (Directory.Exists(scriptsDir))
            {
                var gmlFiles = Directory.GetFiles(scriptsDir, "*.gml");
                var hasAdvancedScript = gmlFiles.Any(f =>
                {
                    var fn = Path.GetFileName(f).ToLowerInvariant();
                    return fn is "draw_hud.gml" or "pre_draw.gml" or "post_draw.gml" || fn.StartsWith("user_event");
                });
                if (hasAdvancedScript)
                    return null;

                long totalScriptBytes = gmlFiles.Sum(f => new FileInfo(f).Length);
                if (totalScriptBytes > 4096)
                    return null;
            }

            var fallbackId = string.IsNullOrWhiteSpace(workshopId) ? Path.GetFileName(modDir) : workshopId;
            var name = ini.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n)
                ? n.Trim()
                : "Buddy " + fallbackId;
            var author = ini.TryGetValue("author", out var a) ? a.Trim() : "";
            var desc = ini.TryGetValue("description", out var d) ? d.Trim() : "";

            string? preview = null;
            foreach (var candidate in new[] { "icon.png", "preview.png", "thumb.png" })
            {
                var p = Path.Combine(modDir, candidate);
                if (File.Exists(p))
                {
                    preview = p;
                    break;
                }
            }

            var suggestedId = CrusadeStageParser.SanitizeId(name);
            var installed = !string.IsNullOrWhiteSpace(buddiesRoot)
                && File.Exists(Path.Combine(buddiesRoot, suggestedId, "buddy.json"));

            return new RoaWorkshopBuddyInfo
            {
                WorkshopId = fallbackId,
                FolderPath = modDir,
                Name = name,
                Author = author,
                Description = desc,
                PreviewPath = preview,
                IsAlreadyInstalled = installed
            };
        }

        private static Dictionary<string, string> ParseGeneralIni(string text)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var inGeneral = false;
            foreach (var rawLine in text.Split('\n'))
            {
                var line = rawLine.Trim();
                if (string.IsNullOrEmpty(line) || line.StartsWith(';') || line.StartsWith('#'))
                    continue;
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    inGeneral = line.Equals("[general]", StringComparison.OrdinalIgnoreCase);
                    continue;
                }
                if (!inGeneral)
                    continue;
                var eq = line.IndexOf('=');
                if (eq <= 0)
                    continue;
                var key = line[..eq].Trim();
                var val = line[(eq + 1)..].Trim();
                if (val.Length >= 2 && val.StartsWith('"') && val.EndsWith('"'))
                    val = val[1..^1];
                dict[key] = val;
            }
            return dict;
        }
    }
}
