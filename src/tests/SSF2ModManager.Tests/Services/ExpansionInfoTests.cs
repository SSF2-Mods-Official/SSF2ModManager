using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ExpansionInfoTests
    {
        [Fact]
        public void FillMissing_PrefersShippedValues()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-expinfo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllBytes(Path.Combine(dir, "fighter.swf"), Encoding.UTF8.GetBytes("swf-bytes"));
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    "{\"name\":\"Shipped\",\"creator\":\"Author\",\"description\":\"Keep me\",\"enabled\":true}");

                ExpansionInfo.FillMissing(dir, new ExpansionInfo.Stamp
                {
                    Name = "Other",
                    Creator = "OtherAuthor",
                    Description = "Overwrite?",
                    DownloadUrl = "https://gamebanana.com/mods/1",
                    GameBananaModId = 1
                });

                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal("Shipped", (string?)info["name"]);
                Assert.Equal("Author", (string?)info["creator"]);
                Assert.Equal("Keep me", (string?)info["description"]);
                Assert.Equal("https://gamebanana.com/mods/1", (string?)info["download"]);
                Assert.Equal(1, (int)info["gamebanana"]!);
                Assert.False(string.IsNullOrWhiteSpace((string?)info["hash"]));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void ContentHash_MatchesSha256OfPrimarySwf()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-expinfo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var bytes = Encoding.UTF8.GetBytes("primary-swf");
                File.WriteAllBytes(Path.Combine(dir, "hero.swf"), bytes);
                File.WriteAllBytes(Path.Combine(dir, "assets.swf"), Encoding.UTF8.GetBytes("ignore"));
                var expected = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
                Assert.Equal(expected, ExpansionInfo.ContentHash(dir));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void WriteCssFields_RemovesCssMeta()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-expinfo-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "css_meta.json"), "{\"displayName\":\"Old\"}");
                ExpansionInfo.WriteCssFields(dir, "New", "new_id", seriesIcon: "icon", oldAssetId: "mario");
                Assert.False(File.Exists(Path.Combine(dir, "css_meta.json")));
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal("New", (string?)info["name"]);
                Assert.Null((string?)info["displayName"]);
                Assert.Equal("new_id", (string?)info["id"]);
                Assert.Equal("icon", (string?)info["seriesIcon"]);
                Assert.True((bool)info["oldassets"]!);
                Assert.Equal("mario", (string?)info["oldassetid"]);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
