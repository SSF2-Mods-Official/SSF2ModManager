using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class PlayDirectTests
    {
        [Fact]
        public void Play_starts_the_root_exe_on_the_calling_thread()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            var nested = Path.Combine(root, "nested");
            Directory.CreateDirectory(nested);
            var exe = Path.Combine(root, "SSF2.exe");
            File.WriteAllText(exe, "");
            File.WriteAllText(Path.Combine(nested, "Super Smash Flash 2 Beta.exe"), "");
            var previous = ShellDirectLaunchService.StartProcess;
            string? started = null;
            var caller = Environment.CurrentManagedThreadId;
            var startThread = -1;
            try
            {
                ShellDirectLaunchService.StartProcess = psi =>
                {
                    started = psi.FileName;
                    startThread = Environment.CurrentManagedThreadId;
                    return null;
                };
                ShellDirectLaunchService.StartGame(root);
                Assert.Equal(exe, started);
                Assert.Equal(caller, startThread);
            }
            finally
            {
                ShellDirectLaunchService.StartProcess = previous;
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }
    }
}
