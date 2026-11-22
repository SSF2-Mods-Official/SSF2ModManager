using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ClassicUniversesTests
    {
        [Fact]
        public void Slugify_sanitizes_display_name()
        {
            Assert.Equal("adventure_time", ClassicUniverses.Slugify("Adventure Time"));
            Assert.Equal("universe", ClassicUniverses.Slugify("   "));
        }

        [Fact]
        public void Upsert_and_list_round_trip()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-classic-uni-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "expansions"));
            try
            {
                var slug = ClassicUniverses.Upsert(root, null, "Adventure Time", new[] { "ooo" });
                Assert.Equal("adventure_time", slug);
                var list = ClassicUniverses.ListForPicker(root);
                Assert.Contains(list, x => x.Key == "adventure_time" && x.Label == "Adventure Time");
                Assert.Equal(ClassicUniverses.NewKey, list[0].Key);
                ClassicUniverses.AppendStage(root, slug, "candykingdom");
                var reg = ClassicUniverses.LoadRegistry(root);
                var stages = reg[slug]!["stages"]!.Select(t => t.ToString()).ToList();
                Assert.Contains("ooo", stages);
                Assert.Contains("candykingdom", stages);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }

        [Fact]
        public void Peek_hides_when_classic_fields_present()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-classic-peek-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    """{"classicMode":{"series":"sonic","teammates":["tails"]},"classicUniverse":"sonic"}""");
                var info = ClassicUniverses.PeekInfoBeside(dir);
                Assert.True(ClassicUniverses.HasSeries(info));
                Assert.True(ClassicUniverses.HasTeammates(info));
                Assert.True(ClassicUniverses.HasClassicUniverse(info));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { /* ignore */ }
            }
        }
    }
}
