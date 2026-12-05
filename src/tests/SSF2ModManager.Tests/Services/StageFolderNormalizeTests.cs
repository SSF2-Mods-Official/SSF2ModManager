using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class StageFolderNormalizeTests
    {
        [Fact]
        public void Apply_RenamesFolderAndSwfToDisplayName()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-stagefolder-" + Guid.NewGuid().ToString("N"));
            var stages = Path.Combine(root, "expansions", "stages");
            var folder = Path.Combine(stages, "fod");
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(Path.Combine(folder, "fod.swf"), "stage");
                File.WriteAllText(Path.Combine(folder, "info.json"),
                    "{\"name\":\"Fountain of Dreams\",\"id\":\"fod\",\"enabled\":true}");

                Assert.True(StageFolderNormalize.Apply(folder));
                var dest = Path.Combine(stages, "Fountain of Dreams");
                Assert.True(Directory.Exists(dest));
                Assert.True(File.Exists(Path.Combine(dest, "Fountain of Dreams.swf")));
                Assert.False(File.Exists(Path.Combine(dest, "fod.swf")));
                Assert.False(Directory.Exists(folder));
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
    }
}
