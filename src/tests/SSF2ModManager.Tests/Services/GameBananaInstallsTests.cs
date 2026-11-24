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

                Directory.CreateDirectory(Path.Combine(ShellWorkspaceService.ExpansionsRoot(shell), "alts", "641874", "mario", "Mario (Kevin Z. Afghani)"));
                GameBananaInstalls.Record(shell, 641874, 1766520, "Alternate Voices Plus",
                    new[] { (OneClickKind.Alt, "alts/641874/mario/Mario (Kevin Z. Afghani)") });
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
    }
}
