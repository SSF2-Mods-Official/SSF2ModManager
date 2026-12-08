using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class DecompileFileChoiceTests
    {
        [Fact]
        public void Chosen_swf_fills_the_path()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-fla-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var file = Path.Combine(dir, "stage.ssf");
            File.WriteAllText(file, "ssf");
            try
            {
                Assert.True(DecompileFileChoice.TryFromPath(file, out var full, out var label));
                Assert.Equal(Path.GetFullPath(file), full);
                Assert.Equal("stage.ssf", label);
                Assert.False(DecompileFileChoice.TryFromPath(Path.Combine(dir, "notes.txt"), out _, out _));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { /* ignore */ }
            }
        }
    }
}
