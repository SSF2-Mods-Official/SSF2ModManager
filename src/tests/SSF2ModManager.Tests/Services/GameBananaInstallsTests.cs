using System;
using System.IO;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class GameBananaInstallsTests
    {
        private static string NewShell()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-gbinstalls-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        [Fact]
        public void Installed_WhileItemsExist_PerBuild()
        {
            var shell = NewShell();
            var other = NewShell();
            try
            {
                var stage = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shell), "draculascastle");
                Directory.CreateDirectory(stage);
                GameBananaInstalls.Record(shell, 149685, 387381, "Fountain of Dreams",
                    new[] { (OneClickKind.Stage, "draculascastle"), (OneClickKind.Song, "bgm_bloodytears") });

                Assert.Contains(149685, GameBananaInstalls.InstalledModIds(shell));
                Assert.Empty(GameBananaInstalls.InstalledModIds(other));

                Directory.CreateDirectory(Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shell), "Mario (Kevin Z. Afghani)"));
                GameBananaInstalls.Record(shell, 641874, 1766520, "Alternate Voices Plus",
                    new[] { (OneClickKind.Alt, "character/Mario (Kevin Z. Afghani)") });
                Assert.Contains(149685, GameBananaInstalls.InstalledModIds(shell));
                Assert.Contains(641874, GameBananaInstalls.InstalledModIds(shell));

                Directory.Delete(stage, true);
                Assert.DoesNotContain(149685, GameBananaInstalls.InstalledModIds(shell));
            }
            finally
            {
                Directory.Delete(shell, true);
                Directory.Delete(other, true);
            }
        }

        [Fact]
        public void Uninstall_DeletesItemsAndClearsRecord()
        {
            var shell = NewShell();
            try
            {
                var stage = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shell), "draculascastle");
                Directory.CreateDirectory(stage);
                File.WriteAllText(Path.Combine(stage, "info.json"), "{\"id\":\"draculascastle\",\"name\":\"FoD\"}");
                var sound = Path.Combine(shell, "data", "sound");
                Directory.CreateDirectory(sound);
                File.WriteAllText(Path.Combine(sound, "bgm_bloodytears.swf"), "x");
                GameBananaInstalls.Record(shell, 149685, 387381, "Fountain of Dreams",
                    new[] { (OneClickKind.Stage, "draculascastle"), (OneClickKind.Song, "bgm_bloodytears") });

                var n = GameBananaInstalls.Uninstall(shell, 149685);
                Assert.True(n >= 1);
                Assert.False(Directory.Exists(stage));
                Assert.False(File.Exists(Path.Combine(sound, "bgm_bloodytears.swf")));
                Assert.DoesNotContain(149685, GameBananaInstalls.InstalledModIds(shell));
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public void Installed_FindsDisplayNameStageFolder_ByInfoId()
        {
            var shell = NewShell();
            try
            {
                var stage = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shell), "Aquarium Park");
                Directory.CreateDirectory(stage);
                File.WriteAllText(Path.Combine(stage, "info.json"),
                    "{\"id\":\"dataquariumpark\",\"name\":\"Aquarium Park\",\"gamebanana\":745133}");
                GameBananaInstalls.Record(shell, 745133, 1902747, "dataquariumpark",
                    new[] { (OneClickKind.Stage, "dataquariumpark") });

                Assert.True(GameBananaInstalls.ItemExists(shell, nameof(OneClickKind.Stage), "dataquariumpark"));
                Assert.Contains(745133, GameBananaInstalls.InstalledModIds(shell));

                var n = GameBananaInstalls.Uninstall(shell, 745133);
                Assert.True(n >= 1);
                Assert.False(Directory.Exists(stage));
                Assert.DoesNotContain(745133, GameBananaInstalls.InstalledModIds(shell));
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public void StampGameBananaId_AddsToInfo()
        {
            var dir = NewShell();
            try
            {
                File.WriteAllText(Path.Combine(dir, "info.json"), "{\"name\":\"Fountain of Dreams\",\"enabled\":true}");
                OneClickReceive.StampGameBananaId(dir, 149685);
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal(149685, (int)info["gamebanana"]!);
                Assert.Equal("Fountain of Dreams", (string?)info["name"]);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void StampInfo_DoesNotOverwriteShippedCreator()
        {
            var dir = NewShell();
            try
            {
                File.WriteAllText(Path.Combine(dir, "info.json"),
                    "{\"name\":\"Shipped\",\"creator\":\"PackAuthor\",\"enabled\":true}");
                OneClickReceive.StampInfo(dir, OneClickReceive.BuildStamp(
                    "Other", "GbAuthor", "desc", "https://example.com", 99, null, null));
                var info = JObject.Parse(File.ReadAllText(Path.Combine(dir, "info.json")));
                Assert.Equal("PackAuthor", (string?)info["creator"]);
                Assert.Equal(99, (int)info["gamebanana"]!);
                Assert.Equal("https://example.com", (string?)info["download"]);
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void DefaultDisplayName_OneStageTakesModName()
        {
            var stage = new OneClickItem { Kind = OneClickKind.Stage, Id = "draculascastle", OriginalName = "Dracula's Castle", Selected = true };
            var song = new OneClickItem { Kind = OneClickKind.Song, Id = "bgm_bloodytears", Selected = true };
            var receipt = new OneClickReceipt { Items = { stage, song } };
            Assert.Equal("Fountain of Dreams", OneClickReceive.DefaultDisplayName(receipt, stage, "Fountain of Dreams"));
            Assert.Equal("bgm_bloodytears", OneClickReceive.DefaultDisplayName(receipt, song, "Fountain of Dreams"));

            var second = new OneClickItem { Kind = OneClickKind.Stage, Id = "other", OriginalName = "Other", Selected = true };
            receipt.Items.Add(second);
            Assert.Equal("Dracula's Castle", OneClickReceive.DefaultDisplayName(receipt, stage, "Fountain of Dreams"));
        }

        [Fact]
        public void DefaultDisplayName_DecodesUrlEncodedSpaces()
        {
            Assert.Equal("Captain Chris", OneClickReceive.DecodeDisplayLabel("Captain%20Chris"));
            var character = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = "chris",
                OriginalName = "Captain%20Chris",
                Selected = true
            };
            var other = new OneClickItem { Kind = OneClickKind.Character, Id = "other", Selected = true };
            var receipt = new OneClickReceipt { Items = { character, other } };
            Assert.Equal("Captain Chris", OneClickReceive.DefaultDisplayName(receipt, character, "Mod"));
            Assert.Equal(
                "Captain Chris",
                OneClickReceive.DefaultDisplayName(
                    new OneClickReceipt { Items = { character } },
                    character,
                    "Captain%20Chris"));
        }

        [Fact]
        public void CharacterInstallName_HashFile_DoesNotStayTheStoredName()
        {
            var character = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = "rikuSBox",
                OriginalName = "rikuSBox",
                DisplayName = "riku f0240 17e72",
                Selected = true
            };
            var name = OneClickReceive.CharacterInstallName(character, "Riku (v0.9b)");
            Assert.Equal("Riku", name);
            Assert.False(OneClickReceive.IsHashFileLabel(name));
            Assert.NotEqual(character.Id, name);
        }

        [Fact]
        public void DownloadJobLabel_HashFileName_UsesModTitle()
        {
            Assert.True(OneClickReceive.IsHashFileLabel("riku_f0240_17e72"));
            Assert.Equal(
                "Riku",
                OneClickReceive.DownloadJobLabel("Riku (v0.9b)", null, "riku_f0240_17e72.7z"));
            var character = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = "rikuSBox",
                OriginalName = "rikuSBox",
                Selected = true
            };
            Assert.Equal(
                "Riku",
                OneClickReceive.DefaultDisplayName(
                    new OneClickReceipt { Items = { character } },
                    character,
                    "Riku (v0.9b)"));
        }

        [Fact]
        public void DefaultDisplayName_YoutubeListingTitle_UsesCleanName()
        {
            const string listing = "[SSF2 Mods v0.9b]: Super Janemba Mod Release!";
            Assert.True(OneClickReceive.IsListingTitle(listing));
            Assert.Equal("Super Janemba", OneClickReceive.CleanListingTitle(listing));

            var character = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = "marth",
                OriginalName = "marth",
                Selected = true
            };
            var receipt = new OneClickReceipt { Items = { character } };
            Assert.Equal("Super Janemba", OneClickReceive.DefaultDisplayName(receipt, character, listing));

            character.OriginalName = "Super Janemba";
            Assert.Equal("Super Janemba", OneClickReceive.DefaultDisplayName(receipt, character, listing));

            // Short GameBanana names still win when alone.
            Assert.Equal(
                "Fountain of Dreams",
                OneClickReceive.DefaultDisplayName(
                    new OneClickReceipt
                    {
                        Items =
                        {
                            new OneClickItem
                            {
                                Kind = OneClickKind.Stage,
                                Id = "draculascastle",
                                OriginalName = "Dracula's Castle",
                                Selected = true
                            }
                        }
                    },
                    new OneClickItem
                    {
                        Kind = OneClickKind.Stage,
                        Id = "draculascastle",
                        OriginalName = "Dracula's Castle",
                        Selected = true
                    },
                    "Fountain of Dreams"));
        }

        [Fact]
        public void NamePair_CharacterOnly_NeverTheId()
        {
            var isaac = new OneClickItem { Kind = OneClickKind.Character, Id = "isaac", OriginalName = "Isaac", DisplayName = "Isaac (Golden Sun)" };
            Assert.Equal(("Isaac", "Isaac (Golden Sun)"), OneClickReceive.NamePair(isaac));
            var linkageOnly = new OneClickItem { Kind = OneClickKind.Character, Id = "isaac2", OriginalName = "isaac2", DisplayName = "Isaac" };
            Assert.Null(OneClickReceive.NamePair(linkageOnly));
            var stage = new OneClickItem { Kind = OneClickKind.Stage, Id = "draculascastle", OriginalName = "draculascastle", DisplayName = "Fountain of Dreams" };
            Assert.Null(OneClickReceive.NamePair(stage));
        }

        [Fact]
        public void NameStage_SetsMappingsName()
        {
            var mappings = JObject.Parse("{\"stage\":{\"bf\":{\"file\":\"bf.swf\",\"name\":\"Battlefield\"}}}");
            OneClickReceive.NameStage(mappings, "bf", "Battlefield 2");
            Assert.Equal("Battlefield 2", (string?)mappings["stage"]!["bf"]!["name"]);
            Assert.Equal("bf.swf", (string?)mappings["stage"]!["bf"]!["file"]);

            OneClickReceive.NameStage(mappings, "draculascastle2", "Fountain of Dreams");
            var entry = mappings["stage"]!["draculascastle2"]!;
            Assert.Equal("Fountain of Dreams", (string?)entry["name"]);
            Assert.Equal("expansions/stages/draculascastle2/draculascastle2.swf", (string?)entry["file"]);
        }

        [Fact]
        public void RawList_NoGameFiles_StopsBeforeDownload()
        {
            Assert.True(OneClickReceive.RawListHasGameFiles(Array.Empty<string>()));
            Assert.True(OneClickReceive.RawListHasGameFiles(new[] { "fod/DAT8.ssf", "fod/Readme.txt" }));
            Assert.False(OneClickReceive.RawListHasGameFiles(new[] { "readme.txt", "preview.png" }));
            Assert.Contains("Nothing was downloaded", OneClickReceive.NothingInFileListMessage(new[] { "readme.txt" }, "X"));
        }

        [Fact]
        public void RecordKept_DropsUncheckedIds()
        {
            var shell = NewShell();
            try
            {
                var stage = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shell), "keepme");
                var gone = Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shell), "scrapme");
                Directory.CreateDirectory(stage);
                Directory.CreateDirectory(gone);
                GameBananaInstalls.Record(shell, 99, 100, "Pack",
                    new[] { (OneClickKind.Stage, "keepme"), (OneClickKind.Character, "scrapme") });
                Directory.Delete(gone, true);

                GameBananaInstalls.RecordKept(shell, 99, "Pack",
                    new[]
                    {
                        (100, (IReadOnlyList<(OneClickKind, string)>)new[]
                        {
                            (OneClickKind.Stage, "keepme"),
                            (OneClickKind.Character, "scrapme")
                        })
                    });

                var entry = GameBananaInstalls.List(shell).Single(e => e.ModId == 99);
                Assert.Single(entry.Files);
                Assert.Equal(100, entry.Files[0].FileId);
                Assert.Single(entry.Files[0].Items);
                Assert.Equal("keepme", entry.Files[0].Items[0].Id);
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public void Record_MergesMultiFileSlices()
        {
            var shell = NewShell();
            try
            {
                Directory.CreateDirectory(Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shell), "a"));
                Directory.CreateDirectory(Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shell), "b"));
                GameBananaInstalls.Record(shell, 7, 1, "Multi",
                    new[] { (OneClickKind.Stage, "a") });
                GameBananaInstalls.Record(shell, 7, 2, "Multi",
                    new[] { (OneClickKind.Character, "b") });

                var entry = GameBananaInstalls.List(shell).Single(e => e.ModId == 7);
                Assert.Equal(2, entry.Files.Count);
                Assert.Contains(entry.Files, f => f.FileId == 1 && f.Items.Any(i => i.Id == "a"));
                Assert.Contains(entry.Files, f => f.FileId == 2 && f.Items.Any(i => i.Id == "b"));
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public async Task ApplyInPlaceUpdate_ReplacesSwf_LeavesSelectPng()
        {
            var shell = NewShell();
            var extract = Path.Combine(Path.GetTempPath(), "ssf2mm-inplace-" + Guid.NewGuid().ToString("N"));
            try
            {
                var folder = Path.Combine(ShellWorkspaceService.StageExpansionsDirectory(shell), "aquariumpark");
                Directory.CreateDirectory(folder);
                var live = Path.Combine(folder, "aquariumpark.swf");
                var select = Path.Combine(folder, "select.png");
                File.WriteAllBytes(live, EmptySwf(1));
                File.WriteAllBytes(select, new byte[] { 1, 2, 3, 4 });
                var selectBefore = File.GetLastWriteTimeUtc(select);
                GameBananaInstalls.RecordKept(shell, 55, "Aquarium",
                    new[] { (10, (IReadOnlyList<(OneClickKind, string)>)new[] { (OneClickKind.Stage, "aquariumpark") }) });

                Directory.CreateDirectory(extract);
                var source = Path.Combine(extract, "new.swf");
                File.WriteAllBytes(source, EmptySwf(2));
                var receipt = new OneClickReceipt
                {
                    ExtractedRoot = extract,
                    Items =
                    {
                        new OneClickItem
                        {
                            Kind = OneClickKind.Stage,
                            Id = "aquariumpark",
                            FullPath = source,
                            Selected = true
                        },
                        new OneClickItem
                        {
                            Kind = OneClickKind.Character,
                            Id = "scrappedchar",
                            FullPath = source,
                            Selected = true
                        }
                    }
                };

                var kept = GameBananaInstalls.KeptItems(shell, 55);
                var result = await OneClickReceive.ApplyInPlaceUpdateAsync(
                    shell, receipt, 55, 99, "Aquarium", kept);

                Assert.Single(result.Updated);
                Assert.Equal("aquariumpark", result.Updated[0].Id);
                Assert.True(result.Skipped >= 1);
                Assert.Equal(2, File.ReadAllBytes(live)[11]); // EmptySwf marker byte
                Assert.Equal(new byte[] { 1, 2, 3, 4 }, File.ReadAllBytes(select));
                Assert.Equal(selectBefore, File.GetLastWriteTimeUtc(select));
                Assert.False(Directory.Exists(
                    Path.Combine(ShellWorkspaceService.CharacterExpansionsDirectory(shell), "scrappedchar")));

                var entry = GameBananaInstalls.List(shell).Single(e => e.ModId == 55);
                Assert.Equal(99, entry.Files[0].FileId);
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
                try { Directory.Delete(extract, true); } catch { }
            }
        }

        private static byte[] EmptySwf(byte marker)
        {
            var swf = new byte[15];
            swf[0] = (byte)'F';
            swf[1] = (byte)'W';
            swf[2] = (byte)'S';
            swf[3] = 9;
            swf[4] = 15;
            swf[10] = 0x18;
            swf[11] = marker;
            return swf;
        }
    }
}
