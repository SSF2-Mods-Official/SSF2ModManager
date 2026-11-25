using System.IO;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ExpansionPackCreditsTests
    {
        [Fact]
        public void Apply_OwnArt_WritesInfoAndTxt()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-packcredits-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "info.json"), "{\"name\":\"Test\",\"creator\":\"Wex\"}");
                ExpansionPackCredits.Apply(dir, new ExpansionPackCredits.Block { OwnArt = true }, "Wex");
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.True((bool)info["credits"]!["ownArt"]!);
                Assert.True(ExpansionPackCredits.HasCredits(dir));
                var paste = File.ReadAllText(Path.Combine(dir, "credits.txt"));
                Assert.Contains("All art by Wex", paste);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void Apply_Others_RequiresEntriesInPaste()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-packcredits-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "info.json"), "{\"name\":\"Test\"}");
                ExpansionPackCredits.Apply(dir, new ExpansionPackCredits.Block
                {
                    OwnArt = false,
                    Entries =
                    {
                        new ExpansionPackCredits.Entry { Name = "Alice", Role = "Art", Url = "https://example.com/a" }
                    }
                });
                var paste = ExpansionPackCredits.FormatPasteFromFolder(dir);
                Assert.Contains("Art by Alice", paste);
                Assert.Contains("https://example.com/a", paste);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }
}
