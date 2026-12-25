using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Maintains Credits.txt in the SSF2 Shell folder from expansions/*/info.json
    /// so shared mod packs always credit creators.
    /// </summary>
    public static class CreditsService
    {
        public const string FileName = "Credits.txt";

        private static readonly HashSet<string> SkipSections = new(StringComparer.OrdinalIgnoreCase)
        {
            "engine", "ssf2mm"
        };

        private static readonly HashSet<string> SkipFolders = new(StringComparer.OrdinalIgnoreCase)
        {
            "decompiled", "resources", "_template", "template"
        };

        public static string CreditsPath(string shellRoot) =>
            Path.Combine(shellRoot, FileName);

        /// <summary>
        /// Scan expansions and rewrite Credits.txt. Restores missing auto-entries;
        /// preserves a trailing "## Notes" section if present.
        /// </summary>
        public static void Update(string? shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || !Directory.Exists(shellRoot))
                return;

            try
            {
                var entries = Scan(shellRoot);
                var path = CreditsPath(shellRoot);
                var notes = StandingCredits(ReadManualNotes(path));
                Write(path, entries, notes);
            }
            catch (Exception ex)
            {
                try { DebugLogger.Error("CreditsService.Update failed", ex); } catch { }
            }
        }

        /// <summary>Update using the resolved SSF2 Shell / build folder.</summary>
        public static void UpdateForActiveShell()
        {
            Update(ShellWorkspaceService.FindBuildFolder() ?? ShellWorkspaceService.FindShellFolder());
        }

        public static List<CreditEntry> Scan(string shellRoot)
        {
            var list = new List<CreditEntry>();
            var expansions = Path.Combine(shellRoot, "expansions");
            if (!Directory.Exists(expansions))
                return list;

            var voicesPlusCount = 0;
            var voicesPlusEnabled = false;
            string? voicesPlusCreator = null;
            var voicesPlusHasFullCredits = false;

            foreach (var sectionDir in Directory.GetDirectories(expansions))
            {
                var section = Path.GetFileName(sectionDir);
                if (SkipSections.Contains(section))
                    continue;

                foreach (var packDir in Directory.GetDirectories(sectionDir))
                {
                    var folder = Path.GetFileName(packDir);
                    if (SkipFolders.Contains(folder))
                        continue;

                    // Nested group folders (e.g. character packs must have assets)
                    if (section.Equals("character", StringComparison.OrdinalIgnoreCase))
                    {
                        var hasSwf = Directory.GetFiles(packDir, "*.swf", SearchOption.TopDirectoryOnly).Length > 0
                                     || File.Exists(Path.Combine(packDir, "assets.swf"))
                                     || File.Exists(Path.Combine(packDir, "info.json"));
                        if (!hasSwf && !File.Exists(Path.Combine(packDir, "info.json")))
                            continue;
                    }

                    var entry = ReadPack(shellRoot, packDir, section, folder);
                    if (entry == null)
                        continue;

                    if (AlternateVoicesPlus.IsVoicesPlusFolder(packDir))
                    {
                        voicesPlusCount++;
                        if (entry.Enabled)
                            voicesPlusEnabled = true;
                        if (entry.HasFullGbCredits && !voicesPlusHasFullCredits)
                        {
                            voicesPlusCreator = entry.Creator;
                            voicesPlusHasFullCredits = true;
                        }
                        else if (voicesPlusCreator == null
                            && !string.IsNullOrWhiteSpace(entry.Creator)
                            && !entry.Creator.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                        {
                            voicesPlusCreator = entry.Creator;
                        }
                        continue;
                    }

                    list.Add(entry);
                }
            }

            if (voicesPlusCount > 0)
            {
                list.Add(new CreditEntry
                {
                    RelativePath = voicesPlusCount == 1 ? "1 pack" : $"{voicesPlusCount} packs",
                    Name = "Alternate Voices Plus",
                    Creator = voicesPlusCreator ?? "Unknown",
                    Type = "voices",
                    Section = "mods",
                    Enabled = voicesPlusEnabled,
                    GameBananaModId = AlternateVoicesPlus.GameBananaModId,
                    HasFullGbCredits = voicesPlusHasFullCredits
                });
            }

            var builtin = Path.Combine(shellRoot, "data", "ssf2mm");
            if (Directory.Exists(builtin))
            {
                foreach (var packDir in Directory.GetDirectories(builtin))
                {
                    var folder = Path.GetFileName(packDir);
                    if (SkipFolders.Contains(folder))
                        continue;
                    var entry = ReadPack(shellRoot, packDir, "essentials", folder);
                    if (entry != null)
                        list.Add(entry);
                }
            }

            return list
                .OrderBy(e => e.Section, StringComparer.OrdinalIgnoreCase)
                .ThenBy(e => e.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static CreditEntry? ReadPack(string shellRoot, string packDir, string section, string folder)
        {
            var infoPath = Path.Combine(packDir, "info.json");
            var modPath = Path.Combine(packDir, "mod.json");
            JObject? info = null;
            JObject? mod = null;

            if (File.Exists(infoPath))
            {
                try { info = JObject.Parse(File.ReadAllText(infoPath)); }
                catch { info = null; }
            }
            if (File.Exists(modPath))
            {
                try { mod = JObject.Parse(File.ReadAllText(modPath)); }
                catch { mod = null; }
            }

            if (info == null && mod == null)
                return null;

            var name = FirstNonEmpty(
                info?["name"]?.ToString(),
                mod?["name"]?.ToString(),
                folder) ?? folder;

            var gbCredits = info?["gbCredits"]?.ToString()?.Trim();
            var hasFullGbCredits = !string.IsNullOrWhiteSpace(gbCredits);
            var creator = FirstNonEmpty(
                gbCredits,
                info?["creator"]?.ToString(),
                info?["author"]?.ToString(),
                mod?["author"]?.ToString(),
                mod?["creator"]?.ToString(),
                "Unknown");

            var gbModId = 0;
            if (info?["gamebanana"] != null && int.TryParse(info["gamebanana"]?.ToString(), out var parsedGb) && parsedGb > 0)
                gbModId = parsedGb;

            var type = FirstNonEmpty(
                info?["type"]?.ToString(),
                section) ?? section;

            var rel = Path.GetRelativePath(shellRoot, packDir).Replace('\\', '/');
            var enabled = true;
            var enabledToken = info?["enabled"];
            if (enabledToken != null && enabledToken.Type != JTokenType.Null)
            {
                try { enabled = enabledToken.Value<bool>(); }
                catch { enabled = true; }
            }

            return new CreditEntry
            {
                RelativePath = rel,
                Name = name.Trim(),
                Creator = (creator ?? "Unknown").Trim(),
                Type = type.Trim(),
                Section = section,
                Enabled = enabled,
                GameBananaModId = gbModId,
                HasFullGbCredits = hasFullGbCredits
            };
        }

        /// <summary>
        /// Saves fetched GameBanana multi-credits onto matching installed pack folders.
        /// For Alternate Voices Plus (many subfolders), saves onto the first matching folder to avoid 100+ writes.
        /// </summary>
        public static bool SaveGameBananaCredits(string shellRoot, int modId, string creditsLine)
        {
            if (string.IsNullOrWhiteSpace(shellRoot) || modId <= 0 || string.IsNullOrWhiteSpace(creditsLine))
                return false;

            var expansions = Path.Combine(shellRoot, "expansions");
            if (!Directory.Exists(expansions))
                return false;

            var updated = false;
            var trimmed = creditsLine.Trim();
            foreach (var sectionDir in Directory.GetDirectories(expansions))
            {
                var section = Path.GetFileName(sectionDir);
                if (SkipSections.Contains(section))
                    continue;
                foreach (var packDir in Directory.GetDirectories(sectionDir))
                {
                    var folder = Path.GetFileName(packDir);
                    if (SkipFolders.Contains(folder))
                        continue;
                    var infoPath = Path.Combine(packDir, "info.json");
                    if (!File.Exists(infoPath))
                        continue;
                    try
                    {
                        var info = ExpansionInfo.Load(packDir);
                        if ((int?)info["gamebanana"] != modId)
                            continue;
                        if (string.Equals(info["gbCredits"]?.ToString()?.Trim(), trimmed, StringComparison.Ordinal))
                        {
                            if (modId == AlternateVoicesPlus.GameBananaModId)
                                return updated;
                            continue;
                        }
                        info["gbCredits"] = trimmed;
                        ExpansionInfo.Save(packDir, info);
                        updated = true;
                        if (modId == AlternateVoicesPlus.GameBananaModId)
                            return true;
                    }
                    catch { }
                }
            }
            return updated;
        }

        private static string? FirstNonEmpty(params string?[] values)
        {
            foreach (var v in values)
            {
                if (!string.IsNullOrWhiteSpace(v))
                    return v.Trim();
            }
            return null;
        }

        /// <summary>The names on the manager Credits page. The wiki Credits page is written from the same file.</summary>
        public static string GeneralCreditsText()
        {
            var file = GeneralFile();
            var sb = new StringBuilder();
            sb.AppendLine(file["product"]?.ToString() ?? "SSF2 Mod Manager");
            sb.Append("Created by ").AppendLine(file["createdBy"]?.ToString() ?? "MasterWex");
            foreach (var person in People())
                sb.Append(person.Name).Append(" — ").AppendLine(person.By);
            return sb.ToString().TrimEnd();
        }

        /// <summary>Gold shimmer tester banner read from wiki/_static/credits.json.</summary>
        public static string TestersBannerText()
        {
            var testers = (GeneralFile()["testers"] as JArray ?? new JArray())
                .Select(t => t?.ToString()?.Trim() ?? "")
                .Where(t => t.Length > 0)
                .ToList();
            return testers.Count == 0
                ? ""
                : "★  " + string.Join("   •   ", testers) + "  ★";
        }

        /// <summary>Standing names stay in Notes, which a launch rewrite keeps. The list is wiki/_static/credits.json.</summary>
        public static string StandingCredits(string notes)
        {
            var people = StandingPeople().ToList();
            var text = (notes ?? "").Replace("- IDK — David (stariwinkle)", "- SSF2 IDK — David (stariwinkle)");
            if (people.All(person => text.Contains(person.Mark, StringComparison.Ordinal)))
                return text;
            foreach (var person in people)
                text = WithoutCreditLine(text, person.Mark);
            var block = string.Join(Environment.NewLine, people.Select(person => "- " + person.Name + " — " + person.By))
                + Environment.NewLine + Environment.NewLine;
            var trimmed = text.TrimStart('\r', '\n');
            if (trimmed.StartsWith("# Add freeform", StringComparison.Ordinal))
                return block + trimmed;
            if (trimmed.Length == 0)
                return block + "# Add freeform credits below this line; they are preserved across updates.";
            return block + trimmed;
        }

        private static JObject? _general;

        private static JObject GeneralFile()
        {
            if (_general != null)
                return _general;
            var asm = typeof(CreditsService).Assembly;
            foreach (var name in asm.GetManifestResourceNames())
            {
                if (!name.EndsWith("credits.json", StringComparison.OrdinalIgnoreCase))
                    continue;
                using var stream = asm.GetManifestResourceStream(name);
                if (stream == null)
                    continue;
                using var reader = new StreamReader(stream);
                _general = JObject.Parse(reader.ReadToEnd());
                return _general;
            }
            throw new InvalidOperationException("credits.json is missing from the manager.");
        }

        private static IEnumerable<(string Name, string By, string Mark)> People()
        {
            foreach (var token in GeneralFile()["lines"] as JArray ?? new JArray())
            {
                var name = token["name"]?.ToString()?.Trim() ?? "";
                var by = token["by"]?.ToString()?.Trim() ?? "";
                var mark = token["mark"]?.ToString()?.Trim();
                if (name.Length == 0 || by.Length == 0)
                    continue;
                if (string.IsNullOrWhiteSpace(mark))
                    mark = by;
                yield return (name, by, mark);
            }
        }

        private static IEnumerable<(string Name, string By, string Mark)> StandingPeople()
        {
            foreach (var p in People())
                yield return p;

            if (GeneralFile()["testers"] is JArray testersArr)
            {
                var testers = testersArr
                    .Select(t => t?.ToString()?.Trim() ?? "")
                    .Where(t => t.Length > 0)
                    .ToList();
                if (testers.Count > 0)
                    yield return ("Testers", string.Join(", ", testers), "Testers — ");
            }
        }

        private static string WithoutCreditLine(string text, string marker)
        {
            var lines = text.Replace("\r\n", "\n").Split('\n');
            return string.Join(Environment.NewLine, lines.Where(line => !line.Contains(marker, StringComparison.Ordinal)));
        }

        private static string ReadManualNotes(string path)
        {
            if (!File.Exists(path))
                return "";

            try
            {
                var text = File.ReadAllText(path);
                var marker = "## Notes";
                var idx = text.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
                if (idx < 0)
                    return "";
                return text.Substring(idx + marker.Length).TrimStart('\r', '\n');
            }
            catch
            {
                return "";
            }
        }

        private static void Write(string path, List<CreditEntry> entries, string notes)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# SSF2 Shell — Mod Credits");
            sb.AppendLine("# Auto-maintained by SSF2 Mod Manager. Verified again when the game launches (manager_bridge).");
            sb.AppendLine("# Removing an entry for an installed mod will restore it on the next update/launch.");
            sb.AppendLine("# Format: Name — Creator  [type]  (relative path)");
            sb.AppendLine();

            string? lastSection = null;
            foreach (var e in entries)
            {
                if (!string.Equals(lastSection, e.Section, StringComparison.OrdinalIgnoreCase))
                {
                    if (lastSection != null)
                        sb.AppendLine();
                    sb.AppendLine("## " + SectionTitle(e.Section));
                    lastSection = e.Section;
                }

                var creator = string.IsNullOrWhiteSpace(e.Creator) ? "Unknown" : e.Creator;
                sb.AppendLine($"- {e.Name} — {creator}  [{e.Type}]  ({e.RelativePath})");
            }

            sb.AppendLine();
            sb.AppendLine("## Notes");
            if (!string.IsNullOrWhiteSpace(notes))
                sb.AppendLine(notes.TrimEnd() + Environment.NewLine);
            else
                sb.AppendLine("# Add freeform credits below this line; they are preserved across updates.");

            File.WriteAllText(path, sb.ToString(), Encoding.UTF8);
        }

        private static string SectionTitle(string section) => section.ToLowerInvariant() switch
        {
            "essentials" => "Essentials",
            "mods" => "Mods",
            "character" => "Characters",
            _ => char.ToUpperInvariant(section[0]) + section.Substring(1)
        };
    }

    public sealed class CreditEntry
    {
        public string RelativePath { get; set; } = "";
        public string Name { get; set; } = "";
        public string Creator { get; set; } = "";
        public string Type { get; set; } = "";
        public string Section { get; set; } = "";
        public bool Enabled { get; set; } = true;
        public int GameBananaModId { get; set; }
        public bool HasFullGbCredits { get; set; }
    }
}
