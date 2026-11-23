using System;
using System.IO;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CharacterFolderNormalizeTests
    {
        [Fact]
        public void Apply_MergesCssMetaAndCleansRootArt()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-charfolder-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "assets"));
            try
            {
                File.WriteAllText(Path.Combine(dir, "css_meta.json"),
                    "{\"displayName\":\"Silver\",\"id\":\"silverth\",\"seriesIcon\":\"sonic_symbol1\"}");
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    "{\"name\":\"\",\"creator\":\"\",\"enabled\":true}");
                File.WriteAllBytes(Path.Combine(dir, "select.png"), new byte[100]);
                File.WriteAllBytes(Path.Combine(dir, "series_icon.svg"), new byte[] { 1, 2, 3 });
                var stamped = new byte[5000];
                new Random(2).NextBytes(stamped);
                File.WriteAllBytes(Path.Combine(dir, "assets", "select.png"), stamped);

                File.WriteAllBytes(Path.Combine(dir, "assets.swf"), new byte[] { 9, 9, 9 });
                File.WriteAllText(Path.Combine(dir, "assets", "name.txt"), "Silver");
                File.WriteAllText(Path.Combine(dir, "assets", "select_from_head.ok"), "id=silverth");
                File.WriteAllText(Path.Combine(dir, "costumes.hue.skip"), "legacy");
                File.WriteAllBytes(Path.Combine(dir, "assets.swf.ssf2mm.bak"), new byte[] { 1, 2, 3 });
                File.WriteAllBytes(Path.Combine(dir, "assets", "charselect.png"), stamped);
                File.WriteAllBytes(Path.Combine(dir, "assets", "cssp.png"), stamped);
                File.WriteAllBytes(Path.Combine(dir, "assets", "classic.png"), stamped);
                Assert.True(CharacterFolderNormalize.Apply(dir));
                Assert.False(File.Exists(Path.Combine(dir, "css_meta.json")));
                Assert.False(File.Exists(Path.Combine(dir, "select.png")));
                Assert.False(File.Exists(Path.Combine(dir, "assets.swf")));
                Assert.False(File.Exists(Path.Combine(dir, "assets", "name.txt")));
                Assert.False(File.Exists(Path.Combine(dir, "assets", "select_from_head.ok")));
                Assert.False(File.Exists(Path.Combine(dir, "costumes.hue.skip")));
                Assert.False(File.Exists(Path.Combine(dir, "assets.swf.ssf2mm.bak")));
                Assert.True(File.Exists(Path.Combine(dir, "assets", "series_icon.svg")));
                Assert.False(File.Exists(Path.Combine(dir, "assets", "cssp.png")));
                Assert.True(File.Exists(Path.Combine(dir, "assets", "classic.png")));
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal("Silver", (string?)info["name"]);
                Assert.Null(info["displayName"]);
                Assert.Equal("silverth", (string?)info["id"]);
                Assert.Equal("sonic_symbol1", (string?)info["seriesIcon"]);
                Assert.NotNull(info["selectFromHead"]);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
