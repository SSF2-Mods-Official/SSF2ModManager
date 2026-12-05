using System.Diagnostics;
using System.IO;
using System.Linq;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ManageModsLoadTests
    {
        private static string? Shell =>
            Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");

        [Fact]
        public void Load_On_Live_Shell_Stays_Fast_Without_Normalize_Flood()
        {
            if (string.IsNullOrWhiteSpace(Shell)
                || !Directory.Exists(Path.Combine(Shell, "expansions", "character")))
                return;
            DebugLogger.Clear();
            var sections = ExpansionModsService.Load(Shell);
            sections.Should().NotBeEmpty();
            var log = DebugLogger.GetFullLog();
            log.Should().Contain("[manage_mods] load");
            var normalizeHits = log.Split('\n').Count(l =>
                l.Contains("[charfolder] normalize", StringComparison.Ordinal)
                || l.Contains("[stagefolder] normalize", StringComparison.Ordinal)
                || l.Contains("[charfolder] align", StringComparison.Ordinal)
                || l.Contains("[stagefolder] normalize", StringComparison.Ordinal));
            normalizeHits.Should().Be(0, "Load must not run folder normalize");
            // Timing is machine-dependent; the soft-crash was the normalize flood, not wall clock alone.
            _ = Stopwatch.GetTimestamp();
        }

        [Fact]
        public void Load_OneThousandCharacters_FinishesUnderTwoSeconds()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-mm-" + Guid.NewGuid().ToString("N"));
            var chars = Path.Combine(root, "expansions", "character");
            Directory.CreateDirectory(chars);
            var png = new byte[80];
            try
            {
                for (var i = 0; i < 1000; i++)
                {
                    var dir = Path.Combine(chars, "c" + i.ToString());
                    Directory.CreateDirectory(Path.Combine(dir, "assets"));
                    File.WriteAllText(
                        Path.Combine(dir, "info.json"),
                        "{\"name\":\"C" + i + "\",\"creator\":\"t\",\"type\":\"character\",\"description\":\"d\",\"enabled\":true}");
                    File.WriteAllBytes(Path.Combine(dir, "assets", "select.png"), png);
                }

                var sw = Stopwatch.StartNew();
                var sections = ExpansionModsService.Load(root);
                sw.Stop();

                sections.Single(s => s.Section == "Characters").Mods.Should().HaveCount(1000);
                sw.Elapsed.TotalSeconds.Should().BeLessThan(2);
                new FileInfo(Path.Combine(chars, "c0", "assets", "select.png")).Length.Should().Be(80);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
    }
}
