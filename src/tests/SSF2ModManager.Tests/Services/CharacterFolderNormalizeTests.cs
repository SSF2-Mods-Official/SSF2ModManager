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
            Assert.True(CharacterFolderNormalize.IsExactPackIdPlaceholder("sukapon ssf2", "sukapon_ssf2"));
            Assert.True(CharacterFolderNormalize.IsExactPackIdPlaceholder("", "gohan"));
            Assert.False(CharacterFolderNormalize.IsExactPackIdPlaceholder("Gohan", "gohan"));
            Assert.False(CharacterFolderNormalize.IsExactPackIdPlaceholder("Sukapon", "sukapon_ssf2"));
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
        public void Download_Keeps_Every_Archive_File()
        {
            var parent = Path.Combine(Path.GetTempPath(), "ssf2mm-archive-" + Guid.NewGuid().ToString("N"));
            var archive = Path.Combine(parent, "archive");
            var installed = Path.Combine(parent, "Chip");
            Directory.CreateDirectory(Path.Combine(archive, "assets"));
            Directory.CreateDirectory(Path.Combine(archive, "shots"));
            Directory.CreateDirectory(installed);
            try
            {
                var costumes = "{\"costumes\":[{\"name\":\"base\"}]}";
                var png = Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg==");
                var jpeg = new byte[64];
                jpeg[0] = 0xFF; jpeg[1] = 0xD8; jpeg[2] = 0xFF; jpeg[3] = 0xE0;
                jpeg[6] = 0x4A; jpeg[7] = 0x46; jpeg[8] = 0x49; jpeg[9] = 0x46;
                jpeg[62] = 0xFF; jpeg[63] = 0xD9;
                File.WriteAllText(Path.Combine(archive, "costumes.json"), costumes);
                File.WriteAllBytes(Path.Combine(archive, "assets", "select.png"), png);
                File.WriteAllBytes(Path.Combine(archive, "shots", "portrait.jpg"), jpeg);
                File.WriteAllBytes(Path.Combine(archive, "chip_aa11_bb22.swf"), new byte[] { 0x46, 0x57, 0x53, 9 });
                File.WriteAllText(Path.Combine(archive, ".ssf2event-merged"), "x");
                File.WriteAllText(Path.Combine(archive, "chip.swf.bak-pre-ssf2event"), "y");
                File.WriteAllText(Path.Combine(installed, "info.json"),
                    "{\"name\":\"Chip\",\"id\":\"chipId\",\"enabled\":true}");
                File.WriteAllBytes(Path.Combine(installed, "chipId.swf"), new byte[] { 0x46, 0x57, 0x53, 9 });

                var folder = CharacterFolderNormalize.PlaceDownloaded(installed, archive);

                Assert.Equal("Chip", Path.GetFileName(folder));
                Assert.True(File.Exists(Path.Combine(folder, "Chip.swf")));
                Assert.False(File.Exists(Path.Combine(folder, "costumes.json")) == false);
                Assert.Equal(costumes, File.ReadAllText(Path.Combine(folder, "costumes.json")));
                AssertRealImage(Path.Combine(folder, "assets", "select.png"), png);
                AssertRealImage(Path.Combine(folder, "shots", "portrait.jpg"), jpeg);
                Assert.False(File.Exists(Path.Combine(folder, ".ssf2event-merged")));
                Assert.Empty(Directory.GetFiles(folder, "*.bak-pre-ssf2event"));
                foreach (var file in Directory.GetFiles(archive, "*", SearchOption.AllDirectories))
                {
                    var rel = Path.GetRelativePath(archive, file);
                    var name = Path.GetFileName(rel);
                    if (name.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)
                        && !rel.Contains(Path.DirectorySeparatorChar))
                        continue;
                    if (name.Equals(".ssf2event-merged", StringComparison.OrdinalIgnoreCase)
                        || name.EndsWith(".bak-pre-ssf2event", StringComparison.OrdinalIgnoreCase))
                        continue;
                    var copied = Path.Combine(folder, rel);
                    Assert.True(File.Exists(copied), rel);
                    Assert.Equal(File.ReadAllBytes(file), File.ReadAllBytes(copied));
                }
            }
            finally
            {
                try { Directory.Delete(parent, true); } catch { }
            }
        }

        private static void AssertRealImage(string path, byte[] expected)
        {
            Assert.True(File.Exists(path), path);
            var bytes = File.ReadAllBytes(path);
            Assert.True(bytes.Length > 24, path);
            var png = bytes.Length > 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47;
            var jpeg = bytes.Length > 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF;
            Assert.True(png || jpeg, path);
            Assert.Equal(expected, bytes);
        }

        [Fact]
        public async Task Download_Path_Lands_Display_Name_Folder()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("SSF2MM_E2E_ONE_CHAR"), "1", StringComparison.Ordinal))
                return;
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            var archive = Environment.GetEnvironmentVariable("SSF2MM_E2E_ARCHIVE");
            Assert.False(string.IsNullOrWhiteSpace(shell));
            Assert.False(string.IsNullOrWhiteSpace(archive));
            Assert.True(File.Exists(Path.Combine(archive!, "costumes.json")));
            var info = JObject.Parse(File.ReadAllText(Path.Combine(archive, "info.json")));
            var display = (string?)info["name"] ?? "";
            var id = (string?)info["id"] ?? display;
            var swf = Directory.GetFiles(archive, "*.swf").FirstOrDefault();
            Assert.False(string.IsNullOrWhiteSpace(swf));
            var work = Path.Combine(Path.GetTempPath(), "ssf2mm-onechar-" + Guid.NewGuid().ToString("N"));
            CopyTree(archive, work);
            var hashName = Path.GetFileNameWithoutExtension(swf) + "_f0240_17e72.swf";
            var hashed = Path.Combine(work, hashName);
            File.Move(Path.Combine(work, Path.GetFileName(swf!)), hashed);
            var item = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = id,
                OriginalName = id,
                DisplayName = Path.GetFileNameWithoutExtension(hashName).Replace('_', ' '),
                FullPath = hashed,
                Selected = true
            };
            var receipt = new OneClickReceipt { Items = new System.Collections.Generic.List<OneClickItem> { item } };
            await OneClickReceive.InstallAsync(shell!, receipt, new[] { item }, modName: display);
            var folder = Path.Combine(shell, "expansions", "character", display);
            Assert.True(Directory.Exists(folder), folder);
            Assert.True(File.Exists(Path.Combine(folder, display + ".swf")));
            Assert.True(File.Exists(Path.Combine(folder, "costumes.json")));
            Assert.False(File.Exists(Path.Combine(folder, ".ssf2event-merged")));
            Assert.Empty(Directory.GetFiles(folder, "*.bak-pre-ssf2event", SearchOption.AllDirectories));
            foreach (var file in Directory.GetFiles(archive, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(archive, file);
                if (rel.EndsWith(".swf", StringComparison.OrdinalIgnoreCase)
                    && !rel.Contains(Path.DirectorySeparatorChar))
                    continue;
                var copied = Path.Combine(folder, rel);
                Assert.True(File.Exists(copied), rel);
                if (rel.EndsWith(".png", StringComparison.OrdinalIgnoreCase)
                    || rel.EndsWith(".jpg", StringComparison.OrdinalIgnoreCase)
                    || rel.EndsWith(".jpeg", StringComparison.OrdinalIgnoreCase))
                    AssertRealImage(copied, File.ReadAllBytes(file));
            }
        }

        [Fact]
        public void PlaceDownloaded_SkipsArchivesAndExecutables()
        {
            var parent = Path.Combine(Path.GetTempPath(), "ssf2mm-norm-skip-" + Guid.NewGuid().ToString("N"));
            var archive = Path.Combine(parent, "archive");
            var installed = Path.Combine(parent, "installed");
            Directory.CreateDirectory(Path.Combine(archive, "assets"));
            Directory.CreateDirectory(installed);
            try
            {
                File.WriteAllText(Path.Combine(archive, "costumes.json"), "{}");
                File.WriteAllBytes(Path.Combine(archive, "huge.zip"), new byte[] { 0x50, 0x4B, 0x03, 0x04 });
                File.WriteAllBytes(Path.Combine(archive, "tool.exe"), new byte[] { 0x4D, 0x5A });
                File.WriteAllBytes(Path.Combine(archive, "assets", "nested.rar"), new byte[] { 0x52, 0x61, 0x72 });
                File.WriteAllBytes(Path.Combine(archive, "assets", "select.png"), new byte[] { 0x89, 0x50, 0x4E, 0x47 });
                File.WriteAllText(Path.Combine(installed, "info.json"),
                    "{\"name\":\"Skip\",\"id\":\"skipId\",\"enabled\":true}");
                File.WriteAllBytes(Path.Combine(installed, "skipId.swf"), new byte[] { 0x46, 0x57, 0x53, 9 });

                var folder = CharacterFolderNormalize.PlaceDownloaded(installed, archive);

                Assert.True(File.Exists(Path.Combine(folder, "costumes.json")));
                Assert.True(File.Exists(Path.Combine(folder, "assets", "select.png")));
                Assert.False(File.Exists(Path.Combine(folder, "huge.zip")));
                Assert.False(File.Exists(Path.Combine(folder, "tool.exe")));
                Assert.False(File.Exists(Path.Combine(folder, "assets", "nested.rar")));
            }
            finally
            {
                try { Directory.Delete(parent, true); } catch { }
            }
        }

        private static void CopyTree(string source, string dest)
        {
            foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                var rel = Path.GetRelativePath(source, file);
                var target = Path.Combine(dest, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, overwrite: true);
            }
        }
    }
}
