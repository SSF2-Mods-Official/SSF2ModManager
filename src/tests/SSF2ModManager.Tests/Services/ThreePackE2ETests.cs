using System.Diagnostics;
using System.IO;
using System.Linq;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    /// <summary>
    /// Full three-build port: install FMC + Sandbox + matz, soft extract, assert every
    /// placed character/stage has usable assets. Opt-in via SSF2MM_E2E_THREE_PACKS=1.
    /// </summary>
    public class ThreePackE2ETests
    {
        private static string? ShellBuild() =>
            Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");

        [Fact]
        public async Task Three_Builds_Port_All_Chars_And_Stages_With_Assets()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("SSF2MM_E2E_THREE_PACKS"), "1",
                    StringComparison.Ordinal))
                return;
            var shell = ShellBuild();
            var fmc = Environment.GetEnvironmentVariable("SSF2_FMC_BETA_ROOT");
            var sandbox = Environment.GetEnvironmentVariable("SSF2_SANDBOX_ROOT");
            if (string.IsNullOrWhiteSpace(shell) || string.IsNullOrWhiteSpace(fmc) || string.IsNullOrWhiteSpace(sandbox)
                || !Directory.Exists(shell))
                return;
            var packs = new (string Path, string Label)[]
            {
                (fmc, "fmc"),
                (sandbox, "sandbox"),
                (Path.Combine(shell, "expansions", "install", "matz-sandbox.zip"), "matz"),
            };
            ShellConfigureLaunchService.IsGameRunning().Should().BeFalse("quit SSF2 first");

            RepairAllSongGuids(shell);

            var allChars = new List<string>();
            var allStages = new List<string>();
            foreach (var (path, label) in packs)
            {
                (Directory.Exists(path) || File.Exists(path)).Should().BeTrue(label + " pack missing: " + path);
                Console.WriteLine($"[e2e] install start {label}…");
                var progress = new Progress<string>(m => Console.WriteLine("[e2e " + label + "] " + m));
                var result = await SandboxFmcPackService.InstallAsync(shell, path, progress);
                Console.WriteLine(
                    $"[e2e] {label} done chars={result.PlacedCharacters.Count} stages={result.PlacedStages.Count} songs={result.Songs} ms={result.ElapsedMs}");
                allChars.AddRange(result.PlacedCharacters);
                allStages.AddRange(result.PlacedStages);
            }

            // Workshop sidecars for Sandbox-extracted tree under install (if present).
            var workshop = Path.Combine(shell, "expansions", "install", "ssf2-sandbox-overhaul", "workshop",
                "character");
            if (Directory.Exists(workshop))
            {
                var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shell);
                foreach (var dir in Directory.GetDirectories(workshop))
                {
                    var dest = Path.Combine(charRoot, Path.GetFileName(dir));
                    if (Directory.Exists(dest))
                        BuilderImportService.InstallUsableCharacterSidecars(dir, dest);
                }
            }

            allChars = allChars.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            allStages = allStages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            // Also include every expansion folder on disk after install (alts / prior).
            var charRootLive = ShellWorkspaceService.CharacterExpansionsDirectory(shell);
            var stageRootLive = ShellWorkspaceService.StageExpansionsDirectory(shell);
            if (Directory.Exists(charRootLive))
            {
                foreach (var d in Directory.GetDirectories(charRootLive))
                    allChars.Add(Path.GetFileName(d));
            }
            if (Directory.Exists(stageRootLive))
            {
                foreach (var d in Directory.GetDirectories(stageRootLive))
                    allStages.Add(Path.GetFileName(d));
            }
            allChars = allChars.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            allStages = allStages.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
            allChars.Count.Should().BeGreaterThan(10, "expected many characters from three builds");
            allStages.Count.Should().BeGreaterThan(20, "expected many stages from three builds");

            var installed = allChars
                .Select(id => (OneClickKind.Character, id))
                .Concat(allStages.Select(id => (OneClickKind.Stage, id)))
                .ToList();
            Console.WriteLine($"[e2e] soft extract chars={allChars.Count} stages={allStages.Count}…");
            await SoftExtractService.RunAsync(shell, installed,
                new Progress<string>(m => Console.WriteLine("[e2e soft] " + m)));
            Console.WriteLine("[e2e] soft extract finished");

            var charFails = new List<string>();
            foreach (var name in Directory.GetDirectories(charRootLive).Select(Path.GetFileName)!)
            {
                var folder = Path.Combine(charRootLive, name!);
                var swf = Directory.GetFiles(folder, "*.swf").Concat(Directory.GetFiles(folder, "*.ssf"))
                    .FirstOrDefault();
                if (swf == null)
                {
                    charFails.Add(name + ": no fighter SWF");
                    continue;
                }
                if (!File.Exists(Path.Combine(folder, "info.json")))
                    charFails.Add(name + ": no info.json");
                var select = Path.Combine(folder, "assets", "select.png");
                if (!File.Exists(select) || new FileInfo(select).Length < 500)
                    charFails.Add(name + ": missing assets/select.png");
                var costumes = Path.Combine(folder, "costumes.json");
                // Workshop packs must keep palette data; hue-only is a fail when costumes.as existed.
                var workshopAs = Path.Combine(workshop, name!, "costumes.as");
                if (File.Exists(workshopAs))
                {
                    if (!File.Exists(costumes) || new FileInfo(costumes).Length < 2000)
                        charFails.Add(name + ": workshop costumes.as not ported to costumes.json");
                    else
                    {
                        var tok = JToken.Parse(File.ReadAllText(costumes));
                        var list = tok["costumes"] as JArray ?? tok as JArray;
                        var colors = list?[0]?["paletteSwap"]?["colors"] as JArray;
                        if (colors == null || colors.Count < 1)
                            charFails.Add(name + ": costumes.json has no palette colors (hue backfill?)");
                    }
                }
            }

            var stageFails = new List<string>();
            foreach (var name in Directory.GetDirectories(stageRootLive).Select(Path.GetFileName)!)
            {
                var folder = Path.Combine(stageRootLive, name!);
                var preview = Path.Combine(folder, "stagepreview.png");
                if (!File.Exists(preview) || new FileInfo(preview).Length < 1000)
                    stageFails.Add(name + ": missing stagepreview.png");
                var swf = Directory.GetFiles(folder, "*.swf").Concat(Directory.GetFiles(folder, "*.ssf"))
                    .FirstOrDefault();
                if (swf == null)
                    stageFails.Add(name + ": no stage SWF");
            }

            charFails.Should().BeEmpty("character asset gaps:\n" + string.Join("\n", charFails));
            stageFails.Should().BeEmpty("stage asset gaps:\n" + string.Join("\n", stageFails));
        }

        private static void RepairAllSongGuids(string shellRoot)
        {
            var sound = Path.Combine(shellRoot, "data", "sound");
            if (!Directory.Exists(sound))
                return;
            var maps = new MappingsEditService();
            var doc = maps.LoadDocumentAsync(shellRoot, exportIfMissing: true)
                .ConfigureAwait(false).GetAwaiter().GetResult();
            var music = doc["music"] as JObject ?? new JObject();
            doc["music"] = music;
            var files = Directory.GetFiles(sound, "bgm_*.swf");
            Console.WriteLine("[e2e] song guid scan n=" + files.Length);
            var n = 0;
            for (var i = 0; i < files.Length; i++)
            {
                var swf = files[i];
                if (i % 25 == 0)
                    Console.WriteLine($"[e2e] song guid {i}/{files.Length}…");
                var id = Path.GetFileNameWithoutExtension(swf);
                var guid = OneClickReceive.ReadSongGuid(File.ReadAllBytes(swf));
                if (string.IsNullOrWhiteSpace(guid))
                    continue;
                var cur = (music[id] as JObject)?["guid"]?.ToString();
                if (string.Equals(cur, guid, StringComparison.Ordinal))
                    continue;
                MappingsEditService.UpsertEntry(doc, "music", id, id + ".swf", name: id, guid: guid);
                n++;
            }
            Console.WriteLine("[e2e] song guid scan done changed=" + n);
            if (n > 0)
            {
                maps.CommitAsync(shellRoot, doc, null, null).ConfigureAwait(false).GetAwaiter().GetResult();
                Console.WriteLine("[e2e] repaired song guids n=" + n);
            }
        }
    }
}
