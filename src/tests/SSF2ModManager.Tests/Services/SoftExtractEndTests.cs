using System.Diagnostics;
using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SoftExtractEndTests
    {
        [Fact]
        public async Task Download_Install_Runs_Ssf2_Until_Done()
        {
            var shell = Path.GetFullPath(Path.Combine(
                FindRepoRoot(), "..", "SSF2 Shell Base", "Build"));
            var exe = Path.Combine(shell, "SSF2.exe");
            if (!File.Exists(exe))
                return; // Local-only E2E fixture (requires local SSF2 Shell Build).
            Assert.False(ShellConfigureLaunchService.IsGameRunning(), "quit SSF2 before this fixture");

            var source = Path.Combine(shell, "data", "character", "gameandwatch.swf");
            Assert.True(File.Exists(source), "missing " + source);

            var folder = Path.Combine(shell, "expansions", "character", "FixtureGaw");
            if (Directory.Exists(folder))
                Directory.Delete(folder, true);
            Directory.CreateDirectory(folder);
            File.Copy(source, Path.Combine(folder, "gameandwatch.swf"));
            File.WriteAllText(Path.Combine(folder, "info.json"),
                "{\"id\":\"gameandwatch\",\"name\":\"Fixture Mr. Game & Watch\",\"enabled\":true,\"type\":\"Character\"}");

            var previous = SoftExtractService.StartGame;
            SoftExtractService.StartGame = SoftExtractService.LaunchForReal;
            DebugLogger.Clear();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(180));
            var watch = Stopwatch.StartNew();
            try
            {
                await SoftExtractService.RunAsync(
                    shell,
                    new[] { (OneClickKind.Character, "FixtureGaw") },
                    progress: null,
                    cancellationToken: cts.Token);
                watch.Stop();

                var log = DebugLogger.GetFullLog();
                var doneAt = log.IndexOf("[soft_extract] reached done", StringComparison.Ordinal);
                var allowedAt = log.IndexOf("[soft_extract] play allowed", StringComparison.Ordinal);
                Assert.True(doneAt >= 0, log);
                Assert.True(allowedAt > doneAt, log);
                Assert.False(SoftExtractService.IsBusy);
                Assert.True(watch.Elapsed < TimeSpan.FromSeconds(180), "elapsed " + watch.Elapsed);
            }
            finally
            {
                SoftExtractService.StartGame = previous;
                try { Directory.Delete(folder, true); } catch { /* ignore */ }
            }
        }

        private static string FindRepoRoot()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir.FullName, "SSF2ModManager.csproj"))
                    || File.Exists(Path.Combine(dir.FullName, "src", "SSF2ModManager.csproj")))
                    return File.Exists(Path.Combine(dir.FullName, "src", "SSF2ModManager.csproj"))
                        ? dir.FullName
                        : dir.Parent!.FullName;
                dir = dir.Parent;
            }
            throw new DirectoryNotFoundException("SSF2ModManager repo root");
        }
    }
}
