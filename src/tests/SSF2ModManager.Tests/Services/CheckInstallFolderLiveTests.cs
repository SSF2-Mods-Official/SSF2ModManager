using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    /// <summary>
    /// Headless Manage Mods → Check install folder: Scan → Install → SoftExtract → MoveProcessed.
    /// Opt-in: SSF2MM_E2E_CHECK_INSTALL=1
    /// </summary>
    public class CheckInstallFolderLiveTests
    {
        private static readonly string Shell =
            @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build";

        private static readonly string ReportPath =
            Path.Combine(Shell, "expansions", "check-install-issues.txt");

        [Fact]
        public async Task Check_Install_Folder_End_To_End()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("SSF2MM_E2E_CHECK_INSTALL"), "1",
                    StringComparison.Ordinal))
                return;

            Directory.Exists(Shell).Should().BeTrue("Shell Build folder");
            ShellConfigureLaunchService.IsGameRunning().Should().BeFalse("quit SSF2 first");

            var folder = InstallFolderService.Ensure(Shell);
            Console.WriteLine("[check_install] scan " + folder);
            var receipt = InstallFolderService.Scan(Shell);
            Console.WriteLine(
                $"[check_install] scan items={receipt.Items.Count} nineb={receipt.LeftOutNineB} unknown={receipt.LeftOutUnknown}");
            foreach (var item in receipt.Items)
                Console.WriteLine($"[check_install] item kind={item.Kind} id={item.Id} name={item.DisplayName} path={item.FullPath}");

            receipt.Items.Count.Should().BeGreaterThan(0, "install folder empty?");
            OneClickReceive.FillDefaultDisplayNames(receipt, "Install folder");
            var softItems = receipt.Items.Where(i => i.Selected).ToList();
            softItems.Count.Should().BeGreaterThan(0);

            var progress = new Progress<string>(m => Console.WriteLine("[check_install] " + m));
            Console.WriteLine($"[check_install] install start n={softItems.Count}");
            var placed = await OneClickReceive.InstallAsync(Shell, receipt, softItems, progress,
                modName: "Install folder");
            Console.WriteLine(
                $"[check_install] installed n={placed.Count} chars={placed.Count(p => p.Kind == OneClickKind.Character)} " +
                $"stages={placed.Count(p => p.Kind == OneClickKind.Stage)} packs={placed.Count(p => p.Kind == OneClickKind.Pack)}");

            Console.WriteLine("[check_install] soft extract start");
            await SoftExtractService.RunAsync(Shell, placed, progress);
            Console.WriteLine("[check_install] soft extract done");

            var sources = receipt.Items
                .Where(i => !string.IsNullOrWhiteSpace(i.FullPath)
                    && i.FullPath.StartsWith(folder, StringComparison.OrdinalIgnoreCase))
                .Select(i => i.FullPath)
                .ToList();
            InstallFolderService.MoveProcessed(Shell, sources);
            Console.WriteLine("[check_install] moved processed n=" + sources.Count);

            WriteIssuesReport(Shell, placed);
            Console.WriteLine("[check_install] report " + ReportPath);
        }

        /// <summary>Opt-in: soft-extract only folders still missing assets/select.png.</summary>
        [Fact]
        public async Task Soft_Extract_Missing_Select()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("SSF2MM_E2E_SOFT_EXTRACT_MISSING"), "1",
                    StringComparison.Ordinal))
                return;

            Directory.Exists(Shell).Should().BeTrue();
            ShellConfigureLaunchService.IsGameRunning().Should().BeFalse("quit SSF2 first");
            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(Shell);
            var missing = Directory.GetDirectories(charRoot)
                .Select(Path.GetFileName)
                .Where(n => n != null)
                .Cast<string>()
                .Where(n => !SoftExtractService.IsCssSelectChip(
                    Path.Combine(charRoot, n, "assets", "select.png")))
                .Select(n => (OneClickKind.Character, n))
                .ToList();
            Console.WriteLine("[soft_missing] n=" + missing.Count + " " + string.Join(",", missing.Select(m => m.Item2)));
            if (missing.Count > 0)
            {
                var progress = new Progress<string>(m => Console.WriteLine("[soft_missing] " + m));
                await SoftExtractService.RunAsync(Shell, missing, progress);
            }
            // Stamped select still needs AdjustColor costumes.json or Play queues via=hue.
            var hue = SoftExtractService.WriteAdjustColorCostumesMissing(Shell, folderOrIds: null);
            Console.WriteLine("[soft_missing] hue costumes n=" + hue);
            var trophies = SoftExtractService.WriteTrophyFromCharselectMissing(Shell, folderOrIds: null);
            Console.WriteLine("[soft_missing] trophy n=" + trophies);
            WriteIssuesReport(Shell, missing);
            Console.WriteLine("[soft_missing] report " + ReportPath);
        }

        private static void WriteIssuesReport(string shell, IReadOnlyList<(OneClickKind Kind, string Id)> placed)
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Check install folder issues — " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine();
            var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(shell);
            var stageRoot = ShellWorkspaceService.StageExpansionsDirectory(shell);

            var chars = Directory.Exists(charRoot)
                ? Directory.GetDirectories(charRoot).Select(Path.GetFileName).Where(n => n != null).Cast<string>().OrderBy(n => n).ToList()
                : new List<string>();
            var stages = Directory.Exists(stageRoot)
                ? Directory.GetDirectories(stageRoot).Select(Path.GetFileName).Where(n => n != null).Cast<string>().OrderBy(n => n).ToList()
                : new List<string>();

            sb.AppendLine($"## Counts");
            sb.AppendLine($"- characters={chars.Count}");
            sb.AppendLine($"- stages={stages.Count}");
            sb.AppendLine($"- placed_rows={placed.Count}");
            sb.AppendLine();

            sb.AppendLine("## Characters missing assets/select.png, selectFromHead, or fighter SWF");
            foreach (var name in chars)
            {
                var folder = Path.Combine(charRoot, name);
                var swf = Directory.GetFiles(folder, "*.swf").Concat(Directory.GetFiles(folder, "*.ssf")).FirstOrDefault();
                var select = Path.Combine(folder, "assets", "select.png");
                var infoPath = Path.Combine(folder, "info.json");
                var issues = new List<string>();
                if (swf == null) issues.Add("no fighter SWF/SSF");
                if (!File.Exists(infoPath)) issues.Add("no info.json");
                if (!SoftExtractService.IsCssSelectChip(select))
                    issues.Add(File.Exists(select)
                        ? "select.png is full portrait, not CSS chip"
                        : "missing/small assets/select.png");
                else if (File.Exists(infoPath))
                {
                    try
                    {
                        var tok = JObject.Parse(File.ReadAllText(infoPath));
                        var stamp = tok["selectFromHead"];
                        if (stamp == null || stamp.Type == JTokenType.Null
                            || (stamp.Type == JTokenType.Boolean && stamp.Value<bool>() == false)
                            || string.IsNullOrWhiteSpace(stamp.ToString()))
                            issues.Add("missing selectFromHead stamp");
                    }
                    catch { issues.Add("bad info.json"); }
                }
                var leftoverPa = Path.Combine(folder, "PA.png");
                if (File.Exists(leftoverPa)) issues.Add("leftover root PA.png");
                if (issues.Count > 0)
                    sb.AppendLine($"- {name}: {string.Join("; ", issues)}");
            }
            sb.AppendLine();

            sb.AppendLine("## Stages missing stagepreview.png or SWF / conflicting vanilla ids");
            var vanillaIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "battlefield", "finaldestination", "final_destination", "fd", "bf"
            };
            foreach (var name in stages)
            {
                var folder = Path.Combine(stageRoot, name);
                var preview = Path.Combine(folder, "stagepreview.png");
                var swf = Directory.GetFiles(folder, "*.swf").Concat(Directory.GetFiles(folder, "*.ssf")).FirstOrDefault();
                var issues = new List<string>();
                if (swf == null) issues.Add("no stage SWF/SSF");
                if (!File.Exists(preview) || new FileInfo(preview).Length < 1000)
                    issues.Add("missing/small stagepreview.png");
                var skip = Path.Combine(folder, SoftExtractService.StagePreviewSkipFileName);
                if (File.Exists(skip)) issues.Add("stagepreview.skip");
                var id = "";
                var infoPath = Path.Combine(folder, "info.json");
                if (File.Exists(infoPath))
                {
                    try
                    {
                        var tok = JObject.Parse(File.ReadAllText(infoPath));
                        id = tok["id"]?.ToString() ?? "";
                    }
                    catch { /* ignore */ }
                }
                if (!string.IsNullOrWhiteSpace(id) &&
                    (vanillaIds.Contains(id) || string.Equals(id, name, StringComparison.OrdinalIgnoreCase) &&
                     (name.Equals("Battlefield", StringComparison.OrdinalIgnoreCase)
                      || name.Equals("Final Destination", StringComparison.OrdinalIgnoreCase))))
                    issues.Add($"possible vanilla id conflict id={id}");
                if (!string.IsNullOrWhiteSpace(id) &&
                    (id.Equals("battlefield", StringComparison.OrdinalIgnoreCase)
                     || id.Equals("finaldestination", StringComparison.OrdinalIgnoreCase)
                     || id.Equals("final_destination", StringComparison.OrdinalIgnoreCase)))
                    issues.Add($"vanilla-like id={id}");
                if (issues.Count > 0)
                    sb.AppendLine($"- {name}: id={id}; {string.Join("; ", issues)}");
            }
            sb.AppendLine();

            sb.AppendLine("## Character list");
            foreach (var name in chars)
                sb.AppendLine("- " + name);
            sb.AppendLine();
            sb.AppendLine("## Stage list");
            foreach (var name in stages)
                sb.AppendLine("- " + name);

            File.WriteAllText(ReportPath, sb.ToString());
        }
    }
}
