using System.IO;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ManageCharacterRowTests
    {
        [Fact]
        public void Alt_sits_under_the_chosen_character_and_clears_back()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-char-row-" + Guid.NewGuid().ToString("N"));
            var characters = Path.Combine(root, "expansions", "character");
            var mario = Path.Combine(characters, "mario");
            var ice = Path.Combine(characters, "ice");
            Directory.CreateDirectory(mario);
            Directory.CreateDirectory(ice);
            File.WriteAllText(Path.Combine(mario, "info.json"), "{\"id\":\"mario\",\"name\":\"Mario\"}");
            File.WriteAllText(Path.Combine(ice, "info.json"), "{\"id\":\"ice\",\"name\":\"Ice\"}");
            File.WriteAllText(Path.Combine(mario, "mario.swf"), "swf");
            File.WriteAllText(Path.Combine(ice, "ice.swf"), "swf");
            try
            {
                CharacterAltsService.MarkAsAlt(root, ice, "mario");
                Assert.True(CharacterAltsService.IsAltPackFolder(ice));
                var sections = ExpansionModsService.Load(root);
                var rows = sections.Single(s => s.Section == "Characters").Mods;
                var marioIndex = rows.FindIndex(r => r.FolderName == "mario");
                var iceIndex = rows.FindIndex(r => r.FolderName == "ice");
                Assert.True(marioIndex >= 0 && iceIndex == marioIndex + 1);
                Assert.Equal("mario", rows[iceIndex].AltOf);

                var opened = "";
                var previous = ManageCharacterList.StartProcess;
                ManageCharacterList.StartProcess = psi =>
                {
                    opened = psi.FileName + " " + psi.Arguments;
                    return null;
                };
                try
                {
                    ManageCharacterList.OpenFolder(ice);
                    Assert.Contains("explorer.exe", opened, StringComparison.OrdinalIgnoreCase);
                    Assert.Contains(ice, opened, StringComparison.OrdinalIgnoreCase);
                }
                finally
                {
                    ManageCharacterList.StartProcess = previous;
                }

                CharacterAltsService.ClearAlt(root, ice);
                Assert.False(CharacterAltsService.IsAltPackFolder(ice));
                var again = ExpansionModsService.Load(root).Single(s => s.Section == "Characters").Mods;
                Assert.All(again, row => Assert.True(string.IsNullOrWhiteSpace(row.AltOf)));
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }
    }
}
