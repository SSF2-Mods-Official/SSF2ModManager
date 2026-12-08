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
            var parent = Path.Combine(Path.GetTempPath(), "ssf2mm-charfolder-" + Guid.NewGuid().ToString("N"));
            var dir = Path.Combine(parent, "silverth");
            Directory.CreateDirectory(Path.Combine(dir, "assets"));
            try
            {
                File.WriteAllText(Path.Combine(dir, "css_meta.json"),
                    "{\"displayName\":\"Silver\",\"id\":\"silverth\",\"seriesIcon\":\"sonic_symbol1\"}");
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    "{\"name\":\"\",\"creator\":\"\",\"enabled\":true}");
                File.WriteAllBytes(Path.Combine(dir, "select.png"), new byte[100]);
                var png = new byte[100];
                png[0] = 0x89; png[1] = 0x50; png[2] = 0x4E; png[3] = 0x47;
                png[4] = 0x0D; png[5] = 0x0A; png[6] = 0x1A; png[7] = 0x0A;
                File.WriteAllBytes(Path.Combine(dir, "series_icon.png"), png);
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
                var aligned = Path.Combine(parent, "Silver");
                Assert.True(Directory.Exists(aligned));
                Assert.False(Directory.Exists(dir));
                Assert.False(File.Exists(Path.Combine(aligned, "css_meta.json")));
                Assert.False(File.Exists(Path.Combine(aligned, "select.png")));
                Assert.False(File.Exists(Path.Combine(aligned, "assets.swf")));
                Assert.False(File.Exists(Path.Combine(aligned, "assets", "name.txt")));
                Assert.False(File.Exists(Path.Combine(aligned, "assets", "select_from_head.ok")));
                Assert.False(File.Exists(Path.Combine(aligned, "costumes.hue.skip")));
                Assert.False(File.Exists(Path.Combine(aligned, "assets.swf.ssf2mm.bak")));
                Assert.True(File.Exists(Path.Combine(aligned, "assets", "series_icon.png")));
                Assert.False(File.Exists(Path.Combine(aligned, "assets", "cssp.png")));
                Assert.True(File.Exists(Path.Combine(aligned, "assets", "classic.png")));
                var info = JObject.Parse(File.ReadAllText(Path.Combine(aligned, "info.json")));
                Assert.Equal("Silver", (string?)info["name"]);
                Assert.Null(info["displayName"]);
                Assert.Equal("Silver", (string?)info["id"]);
                Assert.Equal("sonic_symbol1", (string?)info["seriesIcon"]);
                Assert.NotNull(info["selectFromHead"]);
            }
            finally
            {
                try { Directory.Delete(parent, true); } catch { }
            }
        }

        [Fact]
        public void IsExactPackIdPlaceholder_OnlyExactId()
        {
            Assert.True(CharacterFolderNormalize.IsExactPackIdPlaceholder("gohan", "gohan"));
            Assert.True(CharacterFolderNormalize.IsExactPackIdPlaceholder("", "gohan"));
            Assert.False(CharacterFolderNormalize.IsExactPackIdPlaceholder("Gohan", "gohan"));
            Assert.False(CharacterFolderNormalize.IsExactPackIdPlaceholder("Captain cristiano", "cristiano"));
        }

        [Fact]
        public void UpgradePlaceholderNameFromSwf_UsesSwfDisplayName()
        {
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var gohanSwf = Path.Combine(shell, "expansions", "character", "gohan", "gohan.swf");
            if (!File.Exists(gohanSwf))
                return;
            var parent = Path.Combine(Path.GetTempPath(), "ssf2mm-charfolder-name-" + Guid.NewGuid().ToString("N"));
            var dir = Path.Combine(parent, "gohan");
            Directory.CreateDirectory(dir);
            try
            {
                File.Copy(gohanSwf, Path.Combine(dir, "gohan.swf"));
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    "{\"name\":\"gohan\",\"id\":\"gohan\",\"enabled\":true}");
                Assert.True(CharacterFolderNormalize.UpgradePlaceholderNameFromSwf(dir));
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal("Gohan", (string?)info["name"]);
                Assert.Equal("gohan", (string?)info["id"]);
                Assert.False(CharacterFolderNormalize.UpgradePlaceholderNameFromSwf(dir));
            }
            finally
            {
                try { Directory.Delete(parent, true); } catch { }
            }
        }

        [Fact]
        public void PlaceDownloaded_UsesDisplayName_FillsAssets_DropsMergeFiles()
        {
            var parent = Path.Combine(Path.GetTempPath(), "ssf2mm-download-" + Guid.NewGuid().ToString("N"));
            var mod = Path.Combine(parent, "mod");
            var pack = Path.Combine(parent, "shell", "nightsId");
            Directory.CreateDirectory(Path.Combine(mod, "assets"));
            Directory.CreateDirectory(pack);
            try
            {
                File.WriteAllBytes(Path.Combine(mod, "assets", "select.png"), new byte[] { 9, 8, 7 });
                File.WriteAllText(Path.Combine(pack, "info.json"),
                    "{\"name\":\"Nights\",\"id\":\"nightsId\",\"enabled\":true}");
                File.WriteAllBytes(Path.Combine(pack, "nightsId.swf"), new byte[] { 1, 2, 3, 4 });
                File.WriteAllText(Path.Combine(pack, ".ssf2event-merged"), "merged");
                File.WriteAllBytes(Path.Combine(pack, "nightsId.swf.bak-pre-ssf2event"), new byte[] { 1 });

                var placed = CharacterFolderNormalize.PlaceDownloaded(pack, mod);

                Assert.Equal("Nights", Path.GetFileName(placed));
                Assert.True(File.Exists(Path.Combine(placed, "Nights.swf")));
                Assert.False(File.Exists(Path.Combine(placed, "nightsId.swf")));
                Assert.True(File.Exists(Path.Combine(placed, "assets", "select.png")));
                Assert.False(File.Exists(Path.Combine(placed, ".ssf2event-merged")));
                Assert.Empty(Directory.GetFiles(placed, "*.bak-pre-ssf2event"));
            }
            finally
            {
                try { Directory.Delete(parent, true); } catch { }
            }
        }

        [Fact]
        public void AlignFromDisplayName_RenamesSwfAndIdToMatchName()
        {
            var parent = Path.Combine(Path.GetTempPath(), "ssf2mm-charfolder-" + Guid.NewGuid().ToString("N"));
            var dir = Path.Combine(parent, "Knuckles");
            Directory.CreateDirectory(dir);
            try
            {
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    "{\"name\":\"Knuckles\",\"id\":\"knuckles\",\"enabled\":true}");
                File.WriteAllBytes(Path.Combine(dir, "knuckles.swf"), new byte[] { 1, 2, 3, 4 });
                Assert.True(CharacterFolderNormalize.AlignFromDisplayName(dir, out var aligned));
                Assert.Equal(dir, aligned);
                var swfNames = Directory.GetFiles(dir, "*.swf")
                    .Select(Path.GetFileName)
                    .ToArray();
                Assert.Contains("Knuckles.swf", swfNames);
                Assert.DoesNotContain("knuckles.swf", swfNames);
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal("Knuckles", (string?)info["id"]);
                Assert.Equal("Knuckles", (string?)info["name"]);
            }
            finally
            {
                try { Directory.Delete(parent, true); } catch { }
            }
        }

        [Fact]
        public async Task Download_Path_Lands_Display_Name_Folder()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("SSF2MM_E2E_ONE_CHAR"), "1", StringComparison.Ordinal))
                return;
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                shell = @"C:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build";
            var donor = Path.Combine(shell, "expansions", "character", "Riku", "rikuSBox.swf");
            Assert.True(File.Exists(donor), donor);
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-onechar");
            if (Directory.Exists(work))
                Directory.Delete(work, true);
            Directory.CreateDirectory(Path.Combine(work, "assets"));
            var swf = Path.Combine(work, "nights_f0240_17e72.swf");
            File.Copy(donor, swf);
            File.WriteAllBytes(Path.Combine(work, "assets", "select.png"), new byte[] { 0x89, 0x50, 0x4E, 0x47, 1, 2, 3, 4 });
            var item = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = "rikuSBox",
                OriginalName = "rikuSBox",
                DisplayName = "nights f0240 17e72",
                FullPath = swf,
                Selected = true
            };
            var receipt = new OneClickReceipt { Items = new System.Collections.Generic.List<OneClickItem> { item } };
            await OneClickReceive.InstallAsync(shell, receipt, new[] { item }, modName: "Nights (v0.9b)");
            var folder = Path.Combine(shell, "expansions", "character", "Nights");
            Assert.True(Directory.Exists(folder), folder);
            Assert.True(File.Exists(Path.Combine(folder, "Nights.swf")));
            Assert.NotEmpty(Directory.GetFiles(Path.Combine(folder, "assets")));
            Assert.False(File.Exists(Path.Combine(folder, ".ssf2event-merged")));
            Assert.Empty(Directory.GetFiles(folder, "*.bak-pre-ssf2event"));
        }
    }
}
