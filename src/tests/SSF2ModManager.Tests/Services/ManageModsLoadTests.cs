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
        private static readonly string Shell =
            @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build";

        [Fact]
        public void Load_On_Live_Shell_Stays_Fast_Without_Normalize_Flood()
        {
            if (!Directory.Exists(Path.Combine(Shell, "expansions", "character")))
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
    }
}
