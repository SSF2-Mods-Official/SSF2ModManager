using System;
using System.IO;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CharacterSelectPreviewTests
    {
        [Fact]
        public void ResolveSelectPngPath_PrefersAssetsOverTinyRoot()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-select-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(dir, "assets"));
            try
            {
                File.WriteAllBytes(Path.Combine(dir, "select.png"), new byte[100]);
                File.WriteAllBytes(Path.Combine(dir, "assets.swf"), new byte[200]);
                var stamped = new byte[8000];
                new Random(1).NextBytes(stamped);
                File.WriteAllBytes(Path.Combine(dir, "assets", "select.png"), stamped);

                var path = CharacterSelectPreviewService.ResolveSelectPngPath(dir);
                Assert.Equal(Path.Combine(dir, "assets", "select.png"), path);
                Assert.False(CharacterSelectPreviewService.NeedsExport(dir));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void PageUrlFromInfo_GameBanana()
        {
            var url = ExpansionModsService.PageUrlFromInfo(new JObject { ["gamebanana"] = 149685 });
            Assert.Equal("https://gamebanana.com/mods/149685", url);
        }

        [Fact]
        public void ResolvePageUrl_FallsBackToArchiveInstall()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-pageurl-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(shell);
            try
            {
                ArchiveInstalls.Record(shell, "vcrn9_5N3vE", "Pikachu C",
                    new[] { (OneClickKind.Character, "Pikachu C") });
                var url = ExpansionModsService.ResolvePageUrl(shell, "character", "Pikachu C", new JObject());
                Assert.Equal("https://youtu.be/vcrn9_5N3vE", url);
                Assert.Equal("Ristar by Crew", ExpansionModsService.FormatNameByAuthor("Ristar", "Crew"));
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }
    }
}
