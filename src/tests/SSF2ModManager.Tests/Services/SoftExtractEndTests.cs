using System.Diagnostics;
using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SoftExtractEndTests
    {
        [Fact]
        public async Task Install_Reaches_Done_Then_Play_Allowed()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-extract-end-" + Guid.NewGuid().ToString("N"));
            var character = Path.Combine(root, "expansions", "character", "riku");
            Directory.CreateDirectory(character);
            File.WriteAllText(Path.Combine(character, "info.json"), "{\"id\":\"riku\",\"name\":\"Riku\"}");
            var previous = SoftExtractService.StartGame;
            Assert.False(ShellConfigureLaunchService.IsGameRunning(), "quit SSF2 before this fixture");
            DebugLogger.Clear();
            try
            {
                SoftExtractService.StartGame = (installRoot, _) =>
                {
                    var done = SoftExtractService.DonePath(installRoot);
                    Directory.CreateDirectory(Path.GetDirectoryName(done)!);
                    var psi = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = "/c ping 127.0.0.1 -n 2 >nul & type nul > \"" + done + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true
                    };
                    return Process.Start(psi) ?? throw new InvalidOperationException("stand-in did not start");
                };

                var watch = Stopwatch.StartNew();
                await SoftExtractService.RunAsync(root, new[] { (OneClickKind.Character, "riku") });
                watch.Stop();
                Assert.True(watch.ElapsedMilliseconds > 200, "elapsed " + watch.ElapsedMilliseconds);

                var log = DebugLogger.GetFullLog();
                var doneAt = log.IndexOf("[soft_extract] reached done", StringComparison.Ordinal);
                var allowedAt = log.IndexOf("[soft_extract] play allowed", StringComparison.Ordinal);
                Assert.True(doneAt >= 0, log);
                Assert.True(allowedAt > doneAt, log);
                Assert.False(SoftExtractService.IsBusy);
            }
            finally
            {
                SoftExtractService.StartGame = previous;
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }
    }
}
