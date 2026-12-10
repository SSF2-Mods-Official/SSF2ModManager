using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Alternate Voices Plus is many copies of the same <c>DATnnn.ssf</c>.
    /// Each copy is its own alt of that fighter. Shadow and Tails both use DAT64
    /// and stay separate. Announcer and SFX banks are not fighter alts.
    /// </summary>
    public static class AlternateVoicesPlus
    {
        public const int GameBananaModId = 641874;

        /// <summary>
        /// True when an expansion character folder belongs to Alternate Voices Plus
        /// (voice/alt pack sharing PA &amp; costumes) and should be hidden from main character lists.
        /// </summary>
        public static bool IsVoicesPlusFolder(string folderPath, JObject? info = null)
        {
            if (string.IsNullOrWhiteSpace(folderPath))
                return false;
            try
            {
                info ??= ExpansionInfo.Load(folderPath);
                if ((int?)info["gamebanana"] == GameBananaModId)
                    return true;
                var alts = info["alts"]?.ToString()?.Trim();
                if (!string.IsNullOrWhiteSpace(alts)
                    && (bool?)info["sharePa"] == true
                    && (bool?)info["shareCostumes"] == true)
                    return true;
            }
            catch { }
            return false;
        }
        private static readonly Dictionary<int, string> DatParent = new()
        {
            [0] = "luffy",
            [7] = "wario",
            [35] = "sonic",
            [59] = "lucario",
            [64] = "tails",
            [69] = "bomberman",
            [87] = "rayman",
            [91] = "ness",
            [96] = "captainfalcon",
            [106] = "marth",
            [110] = "krystal",
            [112] = "ryu",
            [114] = "donkeykong",
            [117] = "kirby",
            [118] = "luigi",
            [124] = "jigglypuff",
            [140] = "kingdedede",
            [144] = "ichigo",
            [162] = "metaknight",
            [170] = "luigi",
            [198] = "falco",
            [199] = "pit",
            [222] = "bowser",
            [230] = "ganondorf",
            [239] = "lloyd",
            [263] = "sora",
            [267] = "peach",
            [269] = "megaman",
            [278] = "goku",
            [316] = "zerosuitsamus",
            [322] = "naruto",
            [323] = "samus",
            [325] = "fox",
            [333] = "simon",
            [357] = "mario",
            [359] = "blackmage",
            [362] = "pikachu",
            [368] = "yoshi",
            [370] = "link",
            [374] = "pacman",
            [240] = "zelda"
        };

        /// <summary>
        /// Rows from a <c>voicesplus.json</c> in the zip. Null when the file is missing or not a list.
        /// Each row is the parent character, the zip path, and the parentheses display name.
        /// </summary>
        public static IReadOnlyList<(string Character, string Path, string Name)>? ReadCatalog(Stream json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.ValueKind != JsonValueKind.Array)
                    return null;
                var rows = new List<(string, string, string)>();
                foreach (var el in doc.RootElement.EnumerateArray())
                {
                    var character = el.TryGetProperty("character", out var c) ? c.GetString() : null;
                    var path = el.TryGetProperty("path", out var p) ? p.GetString() : null;
                    var name = el.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (string.IsNullOrWhiteSpace(character) || string.IsNullOrWhiteSpace(path) || string.IsNullOrWhiteSpace(name))
                        continue;
                    rows.Add((character.Trim(), path.Replace('\\', '/').Trim(), name.Trim()));
                }
                return rows;
            }
            catch (JsonException)
            {
                return null;
            }
        }

        /// <summary>Text inside the parentheses of a voice folder, e.g. Mario (Kevin Z. Afghani) → Kevin Z. Afghani.</summary>
        public static string? VoiceLabel(string? folderName)
        {
            if (string.IsNullOrWhiteSpace(folderName))
                return null;
            var m = Regex.Match(folderName, @"\(([^)]+)\)\s*$");
            return m.Success ? m.Groups[1].Value.Trim() : null;
        }

        /// <summary>Parent character id for one voice file, or null when it is not a fighter alt.</summary>
        public static string? ParentId(string relativePath)
        {
            var norm = (relativePath ?? "").Replace('\\', '/');
            var parts = norm.Split('/');
            var file = parts.Length == 0 ? "" : parts[^1];
            if (parts.Any(p => p.Contains("Announcer", StringComparison.OrdinalIgnoreCase)))
                return null;
            if (file.Equals("DAT43.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT141.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT43.swf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("DAT141.swf", StringComparison.OrdinalIgnoreCase))
                return null;
            if (parts.Any(p => p.StartsWith("SFX", StringComparison.OrdinalIgnoreCase)))
                return null;
            if (!parts.Any(p => p.Contains("Voices", StringComparison.OrdinalIgnoreCase)))
                return null;

            if (parts.Any(p => p.Contains("Knuckles", StringComparison.OrdinalIgnoreCase))
                || file.Equals("knuckles.ssf", StringComparison.OrdinalIgnoreCase)
                || file.Equals("knuckles.swf", StringComparison.OrdinalIgnoreCase))
                return "knuckles";
            if (parts.Any(p => p.Contains("Shadow", StringComparison.OrdinalIgnoreCase)))
                return "shadow";
            if (parts.Any(p => p.Contains("Tails", StringComparison.OrdinalIgnoreCase)))
                return "tails";

            var dat = DatNumber(file);
            if (dat == null)
                return null;
            if (parts.Any(p => p.Contains("Waluigi", StringComparison.OrdinalIgnoreCase)) && dat == 170)
                return "waluigi";
            if (DatParent.TryGetValue(dat.Value, out var id))
                return id;
            return null;
        }

        private static int? DatNumber(string file)
        {
            var m = Regex.Match(file, @"^DAT(\d+)\.(?:ssf|swf)$", RegexOptions.IgnoreCase);
            if (!m.Success)
                return null;
            return int.Parse(m.Groups[1].Value);
        }
    }
}
