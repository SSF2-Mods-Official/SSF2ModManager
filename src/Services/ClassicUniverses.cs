using System.IO;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Shared Classic Mode universes: <c>expansions/classic_universes.json</c> plus stock keys.
    /// See Dev Wiki Classic Mode XP.
    /// </summary>
    public static class ClassicUniverses
    {
        public const string FileName = "classic_universes.json";
        public const string NewKey = "__new__";

        /// <summary>Stock ClassicModeData universe keys present in vanilla SSF2.</summary>
        public static readonly string[] VanillaKeys =
        {
            "misc", "mario", "donkeykong", "yoshi", "wario", "zelda", "metroid",
            "kirby", "starfox", "pokemon", "fzero", "earthbound", "fireemblem",
            "gameandwatch", "kidicarus", "chibirobo", "goldensun", "sonic",
            "megaman", "pacman", "bomberman", "finalfantasy", "kingdomhearts",
            "tales", "rayman", "castlevania", "dragonball", "naruto", "bleach",
            "onepiece"
        };

        public static string RegistryPath(string shellRoot) =>
            Path.Combine(shellRoot, "expansions", FileName);

        public static JObject LoadRegistry(string shellRoot)
        {
            var path = RegistryPath(shellRoot);
            if (!File.Exists(path))
                return new JObject();
            try
            {
                return JObject.Parse(File.ReadAllText(path));
            }
            catch
            {
                return new JObject();
            }
        }

        public static void SaveRegistry(string shellRoot, JObject reg)
        {
            var path = RegistryPath(shellRoot);
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, reg.ToString(Newtonsoft.Json.Formatting.Indented));
        }

        public static string Slugify(string? displayName)
        {
            var s = Regex.Replace((displayName ?? "").Trim().ToLowerInvariant(), @"[^a-z0-9]+", "_");
            s = s.Trim('_');
            return string.IsNullOrEmpty(s) ? "universe" : s;
        }

        public static string UniqueSlug(string shellRoot, string? displayName)
        {
            var reg = LoadRegistry(shellRoot);
            var baseSlug = Slugify(displayName);
            var slug = baseSlug;
            var n = 2;
            while (reg[slug] != null)
            {
                slug = baseSlug + "_" + n;
                n++;
            }
            return slug;
        }

        /// <summary>Create or update a named universe. Returns the slug.</summary>
        public static string Upsert(string shellRoot, string? slug, string displayName, IEnumerable<string>? stages)
        {
            var reg = LoadRegistry(shellRoot);
            if (string.IsNullOrWhiteSpace(slug))
                slug = UniqueSlug(shellRoot, displayName);
            var stageArr = new JArray();
            if (stages != null)
            {
                foreach (var id in stages)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                        stageArr.Add(id.Trim());
                }
            }
            reg[slug!] = new JObject
            {
                ["name"] = string.IsNullOrWhiteSpace(displayName) ? slug : displayName.Trim(),
                ["stages"] = stageArr
            };
            SaveRegistry(shellRoot, reg);
            return slug!;
        }

        public static void AppendStage(string shellRoot, string slug, string stageId)
        {
            if (string.IsNullOrWhiteSpace(slug) || string.IsNullOrWhiteSpace(stageId))
                return;
            var reg = LoadRegistry(shellRoot);
            var entry = reg[slug] as JObject;
            if (entry == null)
                return;
            var stages = entry["stages"] as JArray ?? new JArray();
            if (stages.Any(t => string.Equals(t.ToString(), stageId, StringComparison.OrdinalIgnoreCase)))
                return;
            stages.Add(stageId);
            entry["stages"] = stages;
            SaveRegistry(shellRoot, reg);
        }

        /// <summary>(key, label) for Universe dropdowns. Includes + New…</summary>
        public static List<(string Key, string Label)> ListForPicker(string shellRoot)
        {
            var outList = new List<(string, string)> { (NewKey, "+ New…") };
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { NewKey };
            foreach (var v in VanillaKeys)
            {
                if (seen.Add(v))
                    outList.Add((v, v));
            }
            foreach (var prop in LoadRegistry(shellRoot).Properties())
            {
                if (!seen.Add(prop.Name))
                    continue;
                var name = (prop.Value as JObject)?["name"]?.ToString();
                outList.Add((prop.Name, string.IsNullOrWhiteSpace(name) ? prop.Name : name!));
            }
            return outList;
        }

        public static JObject? PeekInfoBeside(string? swfOrFolder)
        {
            if (string.IsNullOrWhiteSpace(swfOrFolder))
                return null;
            string? dir = File.Exists(swfOrFolder)
                ? Path.GetDirectoryName(swfOrFolder)
                : (Directory.Exists(swfOrFolder) ? swfOrFolder : null);
            if (string.IsNullOrWhiteSpace(dir))
                return null;
            var path = Path.Combine(dir, "info.json");
            if (!File.Exists(path))
                return null;
            try
            {
                return JObject.Parse(File.ReadAllText(path));
            }
            catch
            {
                return null;
            }
        }

        public static bool HasSeries(JObject? info)
        {
            var classic = info?["classicMode"] as JObject;
            var series = classic?["series"]?.ToString();
            return !string.IsNullOrWhiteSpace(series);
        }

        public static bool HasTeammates(JObject? info)
        {
            var classic = info?["classicMode"] as JObject;
            if (classic == null) return false;
            var t = classic["teammates"];
            if (t is JArray arr) return arr.Count > 0;
            return !string.IsNullOrWhiteSpace(t?.ToString());
        }

        public static bool HasClassicUniverse(JObject? info) =>
            !string.IsNullOrWhiteSpace(info?["classicUniverse"]?.ToString());

        public static void WriteCharacterClassicMode(string folder, string series, IReadOnlyList<string>? teammates)
        {
            var info = ExpansionInfo.Load(folder);
            var classic = info["classicMode"] as JObject ?? new JObject();
            classic["series"] = series;
            if (teammates != null && teammates.Count > 0)
                classic["teammates"] = new JArray(teammates);
            info["classicMode"] = classic;
            ExpansionInfo.Save(folder, info);
        }

        public static void WriteStageClassicUniverse(string folder, string universeKey)
        {
            var info = ExpansionInfo.Load(folder);
            info["classicUniverse"] = universeKey;
            ExpansionInfo.Save(folder, info);
        }

        /// <summary>Vanilla SSF2 Beta 1.4.0.1 playable roster IDs (fallback when mappings.json is unavailable).</summary>
        private static readonly string[] VanillaCharacterIds =
        {
            "bandanadee", "blackmage", "bomberman", "bowser", "captainfalcon", "chibirobo",
            "dedede", "donkeykong", "falco", "fox", "gameandwatch", "ganondorf", "goku",
            "ichigo", "isaac", "jigglypuff", "kirby", "krystal", "link", "lloyd", "lucario",
            "luffy", "luigi", "mario", "marth", "megaman", "metaknight", "naruto", "ness",
            "pacman", "peach", "pichu", "pikachu", "pit", "rayman", "ryu", "samus", "sandbag",
            "sheik", "simon", "sonic", "sora", "tails", "waluigi", "wario", "yoshi", "zamus",
            "zelda"
        };

        private static readonly HashSet<string> NonRosterPartnerIds = new(StringComparer.OrdinalIgnoreCase)
        {
            "masterhand", "crazyhand", "dummies", "dummy", "empty1", "empty2", "empty3", "random"
        };

        public static List<string> ListPartnerCandidates(string shellRoot)
        {
            var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var loadedFromMappings = false;
            try
            {
                foreach (var rel in new[]
                         {
                             Path.Combine("data", "misc", "mappings.json"),
                             Path.Combine("data", "mappings.json")
                         })
                {
                    var mappingsPath = Path.Combine(shellRoot, rel);
                    if (!File.Exists(mappingsPath))
                        continue;
                    var doc = JObject.Parse(File.ReadAllText(mappingsPath));
                    if (doc["character"] is JObject chars)
                    {
                        foreach (var prop in chars.Properties())
                        {
                            var id = prop.Name?.Trim();
                            if (string.IsNullOrWhiteSpace(id)
                                || id.StartsWith(">>>", StringComparison.Ordinal)
                                || NonRosterPartnerIds.Contains(id))
                                continue;
                            ids.Add(id);
                            loadedFromMappings = true;
                        }
                    }
                    if (loadedFromMappings)
                        break;
                }
            }
            catch { /* fall back to vanilla SSF2 list */ }

            if (!loadedFromMappings)
            {
                foreach (var v in VanillaCharacterIds)
                    ids.Add(v);
            }

            var charRoot = Path.Combine(shellRoot, "expansions", "character");
            if (Directory.Exists(charRoot))
            {
                foreach (var dir in Directory.EnumerateDirectories(charRoot))
                {
                    var info = ExpansionInfo.Load(dir);
                    if (info["isEcho"]?.Value<bool>() == true)
                        continue;
                    var id = info["id"]?.ToString();
                    if (string.IsNullOrWhiteSpace(id))
                        id = Path.GetFileName(dir);
                    if (!string.IsNullOrWhiteSpace(id) && !NonRosterPartnerIds.Contains(id!))
                        ids.Add(id!);
                }
            }

            var list = ids.ToList();
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }
    }
}
