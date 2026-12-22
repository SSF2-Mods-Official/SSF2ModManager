using System.IO;
using System.IO.Compression;
using System.Text;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class OneClickReceiveTests
    {
        [Fact]
        public void OneClickLaunch_IsNotAnInstall()
        {
            ProtocolService.IsOneClickLaunch(
                "ssf2mm://https//gamebanana.com/mmdl/1768124,Mod,698679").Should().BeTrue();
            OneClickReceive.DirectDownloadUrl("https://gamebanana.com/mmdl/1768124")
                .Should().Be("https://gamebanana.com/dl/1768124");
            OneClickReceive.FormatDownload(4_500_000, 9_000_000)
                .Should().Be("Downloading… 50% (4.3 MB / 8.6 MB)");
        }

        [Fact]
        public void DocumentClass_Main_And_MainTimeline()
        {
            SwfPackage.DocumentClass(Swf("Main", "jumpSpeed")).Should().Be("Main");
            SwfPackage.DocumentClass(Swf("MainTimeline", "stage_finaldestination")).Should().Be("MainTimeline");
            SwfPackage.DocumentClass(Swf("triplebaka_fla.MainTimeline", "stage_triplebaka"))
                .Should().Be("triplebaka_fla.MainTimeline");
            SwfPackage.IsBetaDocument("Main").Should().BeTrue();
            SwfPackage.IsTimelineDocument("smashville_fla.MainTimeline").Should().BeTrue();
        }

        [Fact]
        public void DocumentClass_Reads_A_Wrapped_Ssf()
        {
            var wrapped = DataFolderCompression.Wrap(Swf("Main", "backgrounds"));
            SwfPackage.DocumentClass(wrapped).Should().Be("Main");
        }

        [Fact]
        public void Classify_Prefers_Own_Slot_And_Leaves_Over_Unchecked()
        {
            var dir = Temp();
            try
            {
                Write(dir, Path.Combine("Own Slot", "triplebaka.ssf"), Swf("Main", "stage_triplebaka"));
                Write(dir, Path.Combine("Over Smashville", "DAT63.ssf"), Swf("Main", "stage_smashville"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.Items.Should().HaveCount(2);
                receipt.Items.Single(i => i.Id == "triplebaka").Selected.Should().BeTrue();
                receipt.Items.Single(i => i.Id == "smashville").Selected.Should().BeFalse();
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Classify_Lists_Sandbox_And_Leaves_Out_9b()
        {
            var dir = Temp();
            try
            {
                Write(dir, Path.Combine("Sandbox", "throne.ssf"), Swf("Main", "stage_finaldestination"));
                Write(dir, Path.Combine("V.9B", "DAT25.ssf"), Swf("MainTimeline", "stage_finaldestination"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.LeftOutNineB.Should().Be(1);
                receipt.Items.Should().ContainSingle();
                receipt.Items[0].Kind.Should().Be(OneClickKind.Stage);
                receipt.Items[0].RelativePath.Should().Contain("Sandbox");
                receipt.Items[0].Selected.Should().BeTrue();
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Classify_Prefers_Sandbox_Character_Over_Another_Beta_Copy()
        {
            var dir = Temp();
            try
            {
                Write(dir, Path.Combine("SSF2 BETA", "DAT39.ssf"), Swf("Main", "jumpSpeed"));
                Write(dir, Path.Combine("SSF2 SANDBOX", "data", "character", "Chell.ssf"), Swf("Main", "statsName"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.LeftOutOtherVersions.Should().Be(1);
                receipt.Items.Should().ContainSingle();
                receipt.Items[0].Kind.Should().Be(OneClickKind.Character);
                receipt.Items[0].RelativePath.Should().Contain("SANDBOX");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Classify_Prefers_BetaFmc_Over_Fmc_And_Root_Dat()
        {
            var dir = Temp();
            try
            {
                Write(dir, "DAT67.ssf", Swf("naruto_fla.MainTimeline", "getChar1"));
                Write(dir, Path.Combine("FMC Version", "gojo.ssf"), Swf("gojo_fla.MainTimeline", "getChar1"));
                Write(dir, Path.Combine("Beta FMC Version", "gojo.ssf"), Swf("gojo_fla.MainTimeline", "getChar1"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.LeftOutOtherVersions.Should().Be(2);
                receipt.Items.Should().ContainSingle();
                receipt.Items[0].Kind.Should().Be(OneClickKind.Character);
                receipt.Items[0].RelativePath.Should().Contain("Beta FMC Version");
                receipt.Items[0].Selected.Should().BeTrue();
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Classify_Stage_Keeps_Its_Songs()
        {
            var dir = Temp();
            try
            {
                Write(dir, Path.Combine("stage", "DAT372.ssf"), Swf("Main", "backgrounds\0stage_smashville\0bgm_djkk\0bgm_kkcruisin"));
                Write(dir, Path.Combine("sound", "bgm_djkk.ssf"), Swf("Main", "bgm_djkk"));
                Write(dir, Path.Combine("sound", "bgm_kkcruisin.ssf"), Swf("Main", "bgm_kkcruisin"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Stage && i.Id == "smashville");
                receipt.Items.Where(i => i.Kind == OneClickKind.Song).Select(i => i.Id)
                    .Should().BeEquivalentTo(new[] { "bgm_djkk", "bgm_kkcruisin" });
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Classify_Pack_Is_A_2_0_Archive()
        {
            var dir = Temp();
            var zip = Path.Combine(dir, "pack.zip");
            try
            {
                using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    var entry = archive.CreateEntry("ssf2mm-pack.json");
                    using var writer = new StreamWriter(entry.Open());
                    writer.Write("{\"format\":\"ssf2mm-pack\",\"mods\":[]}");
                }
                var receipt = OneClickReceive.ClassifyArchive(zip);
                try
                {
                    receipt.IsPack.Should().BeTrue();
                    receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Pack);
                }
                finally
                {
                    receipt.Cleanup();
                }
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void PlanSongIds_Uses_The_Next_Free_Id_When_The_Stock_Id_Is_Taken()
        {
            var map = OneClickReceive.PlanSongIds(
                new[] { "bgm_joggingcountdown", "bgm_minorcircuit", "bgm_djkk" },
                new[] { "bgm_joggingcountdown" });
            map.Should().ContainKey("bgm_joggingcountdown");
            map["bgm_joggingcountdown"].Should().Be("bgm_joggingcountdown2");
            map.ContainsKey("bgm_minorcircuit").Should().BeFalse();
            map.ContainsKey("bgm_djkk").Should().BeFalse();
        }

        [Fact]
        public void PlanSongIds_Uses_SongName_When_Stock_Id_Is_Taken()
        {
            var map = OneClickReceive.PlanSongIds(
                new[] { ("bgm_bombermanstheme", "Bomberman Theme"), ("bgm_custompack", (string?)null) },
                new[] { "bgm_bombermanstheme", "bgm_alcatraz" });
            map.Should().ContainKey("bgm_bombermanstheme");
            map["bgm_bombermanstheme"].Should().Be("bgm_bombermantheme");
            map.ContainsKey("bgm_custompack").Should().BeFalse();
        }

        [Fact]
        public void PlanSongIds_Accepts_Compact_Bgm_Ids()
        {
            var map = OneClickReceive.PlanSongIds(
                new (string, string?)[] { ("bgmbombermanstheme", "Bomberman Theme") },
                new[] { "bgmbombermanstheme" });
            map.Should().ContainKey("bgmbombermanstheme");
            map["bgmbombermanstheme"].Should().Be("bgm_bombermantheme");
        }

        [Fact]
        public void PreferredSongLinkage_Prefixes_Bgm()
        {
            OneClickReceive.PreferredSongLinkage("Bomberman Theme", "bgmbombermanstheme")
                .Should().Be("bgm_bombermantheme");
            OneClickReceive.PreferredSongLinkage(null, "bgm_alcatraz")
                .Should().Be("bgm_alcatraz");
        }

        [Fact]
        public void PreferCompanionSongs_Selects_Songs_When_A_Stage_Is_On()
        {
            var items = new List<OneClickItem>
            {
                new() { Kind = OneClickKind.Stage, Id = "bombfactory", Selected = true },
                new() { Kind = OneClickKind.Song, Id = "bgmbombermanstheme", Selected = false },
                new() { Kind = OneClickKind.Song, Id = "bgmalcatraz", Selected = false },
            };
            OneClickReceive.PreferCompanionSongs(items);
            items.Where(i => i.Kind == OneClickKind.Song).Should().OnlyContain(s => s.Selected);
        }

        [Fact]
        public void Classify_Real_GameBanana_Archives_When_Cached()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-oneclick");
            var triple = Path.Combine(root, "triple_baka.rar");
            if (!File.Exists(triple))
                return;

            AssertArchive(Path.Combine(root, "triple_baka.rar"), receipt =>
            {
                receipt.LeftOutNineB.Should().Be(0);
                receipt.Items.Should().NotBeEmpty();
            });
            AssertArchive(Path.Combine(root, "bowletta.rar"), receipt =>
            {
                receipt.LeftOutNineB.Should().Be(0);
                receipt.Items.Should().NotBeEmpty();
            });
            AssertArchive(Path.Combine(root, "alrest.rar"), receipt =>
            {
                receipt.Items.Should().Contain(i => i.Kind == OneClickKind.Stage);
                receipt.Items.Where(i => i.Kind == OneClickKind.Song).Select(i => i.Id)
                    .Should().BeEquivalentTo(new[] { "bgm_djkk", "bgm_kkcruisin" });
            });
            AssertArchive(Path.Combine(root, "megaman.rar"), receipt =>
            {
                receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Character);
            });
            AssertArchive(Path.Combine(root, "chell.rar"), receipt =>
            {
                receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Character);
                receipt.Items[0].RelativePath.ToLowerInvariant().Should().Contain("sandbox");
            });
            AssertArchive(Path.Combine(root, "nick_vhs.rar"), receipt =>
            {
                receipt.Items.Should().Contain(i => i.Kind == OneClickKind.Stage && i.Id == "battlefield2");
                receipt.Items.Count(i => i.Kind == OneClickKind.Song).Should().Be(7);
                receipt.Items.Should().NotContain(i => i.RelativePath.Contains("mappings", StringComparison.OrdinalIgnoreCase));
            });
            var shadow = Path.Combine(root, "shadow.zip");
            if (!File.Exists(shadow))
                return;
            AssertArchive(shadow, receipt =>
            {
                receipt.Items.Should().Contain(i => i.Kind == OneClickKind.Character);
                receipt.Items.Should().OnlyContain(i => i.RelativePath.Contains("Sandbox", StringComparison.OrdinalIgnoreCase));
                receipt.LeftOutOtherVersions.Should().BeGreaterThan(0);
            });
        }

        private static void AssertArchive(string path, Action<OneClickReceipt> assert)
        {
            var receipt = OneClickReceive.ClassifyArchive(path);
            try
            {
                assert(receipt);
            }
            finally
            {
                receipt.Cleanup();
            }
        }

        private static string Temp()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-oneclick-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            return dir;
        }

        private static void Write(string root, string relative, byte[] bytes)
        {
            var path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, bytes);
        }

        [Fact]
        public void Classify_Lists_MainTimeline_Stage()
        {
            var dir = Temp();
            try
            {
                Write(dir, "Olympus Coliseum/DAT50.ssf", Swf("chaosshrine_fla.MainTimeline", "stage_chaosshrine"));
                Write(dir, "beta/stage.ssf", Swf("Main", "stage_battlefield"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.LeftOutNineB.Should().Be(0);
                receipt.Items.Should().Contain(i => i.Kind == OneClickKind.Stage && i.Id == "battlefield");
                receipt.Items.Should().Contain(i => i.Kind == OneClickKind.Stage && i.Id == "chaosshrine");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void Classify_Lists_A_NineB_Folder_When_It_Is_The_Only_Copy()
        {
            var dir = Temp();
            try
            {
                Write(dir, Path.Combine("V.9B", "DAT25.ssf"), Swf("MainTimeline", "stage_finaldestination"));
                var receipt = OneClickReceive.ClassifyDirectory(dir);
                receipt.LeftOutNineB.Should().Be(0);
                receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Stage && i.Id == "finaldestination");
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void ClassifyArchive_Accepts_Bare_Swf_Without_Zip()
        {
            var dir = Temp();
            try
            {
                var path = Path.Combine(dir, "download.bin");
                File.WriteAllBytes(path, Swf("Main", "stage_hakurei"));
                // Pretend Drive saved CWS/FWS bytes with a .bin name (pre-magic rename).
                var receipt = OneClickReceive.ClassifyArchive(path);
                receipt.Items.Should().ContainSingle(i => i.Kind == OneClickKind.Stage);
                OneClickReceive.IsSwfOrSsfFile(path).Should().BeTrue();
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void ExtensionFromMagic_Detects_Swf()
        {
            var dir = Temp();
            try
            {
                var path = Path.Combine(dir, "x.bin");
                File.WriteAllBytes(path, Swf("Main", "stage_x"));
                // ExtensionFromMagic is private; ClassifyArchive path rename is covered above.
                // Public helper:
                OneClickReceive.IsSwfOrSsfFile(path).Should().BeTrue();
                var cws = Path.Combine(dir, "cws.bin");
                var bytes = Swf("Main", "stage_y");
                bytes[0] = (byte)'C';
                File.WriteAllBytes(cws, bytes);
                OneClickReceive.IsSwfOrSsfFile(cws).Should().BeTrue();
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void PreviewCandidates_Lists_Youtube_Thumb()
        {
            var dir = Temp();
            try
            {
                var yt = Path.Combine(dir, OneClickReceive.YoutubeShotsFolder);
                Directory.CreateDirectory(yt);
                var thumb = Path.Combine(yt, "youtube thumbnail.jpg");
                File.WriteAllBytes(thumb, new byte[] { 0xFF, 0xD8, 0xFF, 0xD9 });
                var receipt = new OneClickReceipt { ExtractedRoot = dir };
                var list = OneClickReceive.PreviewCandidates(receipt);
                list.Should().ContainSingle();
                OneClickReceive.IsYoutubeShot(receipt, list[0]).Should().BeTrue();
            }
            finally
            {
                Directory.Delete(dir, true);
            }
        }

        [Fact]
        public void ReadSongGuid_ReadsPoolStringAfterGuidKey()
        {
            var value = "tboz-rugrats-my-getaway";
            var bytes = new byte[6 + value.Length];
            bytes[0] = 4;
            bytes[1] = (byte)'g';
            bytes[2] = (byte)'u';
            bytes[3] = (byte)'i';
            bytes[4] = (byte)'d';
            bytes[5] = (byte)value.Length;
            Encoding.ASCII.GetBytes(value).CopyTo(bytes, 6);
            OneClickReceive.ReadSongGuid(bytes).Should().Be(value);
        }

        [Fact]
        public void ReadSongGuid_PrefersMainDocumentClassKey()
        {
            // Stock ABC guid first, then Main_bgm_*$packKey (what the game validates).
            var stock = "6b874fce-beb1-11e6-a4a6-cec0c932ce01";
            var pack = "9809fad5-7f80-4f1b-9a88-911f240cb62d";
            var main = "Main_bgm_fdbrawl$" + pack;
            var bytes = new byte[6 + stock.Length + 2 + main.Length];
            bytes[0] = 4;
            Encoding.ASCII.GetBytes("guid").CopyTo(bytes, 1);
            bytes[5] = (byte)stock.Length;
            Encoding.ASCII.GetBytes(stock).CopyTo(bytes, 6);
            var at = 6 + stock.Length;
            bytes[at++] = (byte)'X';
            bytes[at++] = (byte)'Y';
            Encoding.ASCII.GetBytes(main).CopyTo(bytes, at);
            OneClickReceive.ReadSongGuid(bytes).Should().Be(pack);
        }

        [Fact]
        public void ReadSongGuid_FdbrawlSwf_WhenPresent()
        {
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var path = Path.Combine(shell, "data", "sound", "bgm_fdbrawl.swf");
            if (!File.Exists(path))
                return;
            var guid = OneClickReceive.ReadSongGuid(File.ReadAllBytes(path));
            guid.Should().Be("9809fad5-7f80-4f1b-9a88-911f240cb62d");
        }

        private static byte[] Swf(string documentClass, string extra, byte version = 15)
        {
            var name = Encoding.UTF8.GetBytes(documentClass);
            var extraBytes = Encoding.ASCII.GetBytes(extra);
            var bodyLen = 2 + 2 + name.Length + 1;
            if (bodyLen >= 63)
                throw new InvalidOperationException("Test document class is too long for a short tag.");
            var len = 8 + 1 + 2 + 2 + 2 + bodyLen + 2 + extraBytes.Length;
            var swf = new byte[len];
            swf[0] = (byte)'F';
            swf[1] = (byte)'W';
            swf[2] = (byte)'S';
            swf[3] = version;
            swf[4] = (byte)len;
            swf[5] = (byte)(len >> 8);
            swf[6] = (byte)(len >> 16);
            swf[7] = (byte)(len >> 24);
            var p = 13;
            var code = (76 << 6) | bodyLen;
            swf[p++] = (byte)code;
            swf[p++] = (byte)(code >> 8);
            swf[p++] = 1;
            swf[p++] = 0;
            swf[p++] = 0;
            swf[p++] = 0;
            Buffer.BlockCopy(name, 0, swf, p, name.Length);
            p += name.Length;
            swf[p++] = 0;
            p += 2;
            Buffer.BlockCopy(extraBytes, 0, swf, p, extraBytes.Length);
            return swf;
        }

        [Fact]
        public void DownloadJobLabel_SkipsChangelogNoteAndJunkFilename()
        {
            var label = OneClickReceive.DownloadJobLabel(
                "Fire Mario — Transformation FS",
                "fix for custom palettes",
                "extract_inside_the_data_folder_19bc2.rar");

            Assert.Equal("Fire Mario — Transformation FS", label);

            var label2 = OneClickReceive.DownloadJobLabel(
                "Fire Mario — Transformation FS",
                "made the HUD PA flash while transforming",
                "extract_into_the_data_folder.rar");

            Assert.Equal("Fire Mario — Transformation FS", label2);
        }

        [Fact]
        public void DownloadJobLabel_KeepsValidFileDescription()
        {
            var label = OneClickReceive.DownloadJobLabel(
                "Mario Pack",
                "Fire Mario",
                "extract_inside_the_data_folder_19bc2.rar");

            Assert.Equal("Fire Mario", label);
        }

        [Fact]
        public void CharacterAltIdentity_FindsVanillaMarioForDat357AndNeverSuggestsSelf()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm_dat357_test_" + Guid.NewGuid().ToString("N"));
            try
            {
                var miscDir = Path.Combine(root, "data", "misc");
                var charDir = Path.Combine(root, "expansions", "character", "Fire Mario — Transformation FS");
                Directory.CreateDirectory(miscDir);
                Directory.CreateDirectory(charDir);
                File.WriteAllText(
                    Path.Combine(miscDir, "mappings.json"),
                    "{\"character\":{\"mario\":{\"file\":\"mario.swf\",\"name\":\"Mario\",\"file_pub\":\"DAT357.ssf\"}}}");
                File.WriteAllText(
                    Path.Combine(charDir, "info.json"),
                    "{\"id\":\"Fire_Mario___Transformation_FS\",\"name\":\"Fire Mario — Transformation FS\",\"sourceCharacter\":\"mario\"}");

                var item = new OneClickItem
                {
                    Kind = OneClickKind.Character,
                    Id = "Fire Mario — Transformation FS",
                    InstalledId = "Fire Mario — Transformation FS",
                    RelativePath = "Fire Mario — Transformation FS",
                    SourceCharacterId = "mario",
                    SourceRelativePath = "DAT357.ssf"
                };

                var vanilla = CharacterAltIdentity.TryFindVanillaCharacter(root, item);
                Assert.NotNull(vanilla);
                Assert.Equal("mario", vanilla!.Value.Id);
                Assert.Equal("Mario", vanilla.Value.DisplayName);

                var suggested = CharacterAltIdentity.FindSuggestedParent(root, item, "Fire Mario — Transformation FS");
                Assert.Equal("mario", suggested.ParentId);
                Assert.Equal("Mario", suggested.ParentDisplayName);
                Assert.Equal(CharacterAltsService.AltKindFull, suggested.SuggestedAltKind);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void CharacterInstallName_KeepsProperlyCasedVanillaNameMatchingSourceId()
        {
            var item = new OneClickItem
            {
                Kind = OneClickKind.Character,
                Id = "mario",
                SourceCharacterId = "mario",
                DisplayName = "Mario"
            };

            var name = OneClickReceive.CharacterInstallName(item, "Fire Mario — Transformation FS");

            Assert.Equal("Mario", name);
        }

        [Fact]
        public async Task ApplyKeepEditsAsync_RestoresOriginalAltFileWhenFullAltAndDeletesWhenStandalone()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm_orig_alt_" + Guid.NewGuid().ToString("N"));
            try
            {
                var charDir = Path.Combine(root, "expansions", "character", "Mario2");
                Directory.CreateDirectory(charDir);
                File.WriteAllText(Path.Combine(charDir, "info.json"), "{\"id\":\"Mario2\",\"name\":\"Fire Mario\"}");
                File.WriteAllBytes(Path.Combine(charDir, "Mario2.swf"), new byte[] { 1, 2, 3 });
                File.WriteAllBytes(Path.Combine(charDir, ".orig_mario.ssf"), new byte[] { 9, 8, 7 });

                var receipt = new OneClickReceipt
                {
                    ExtractedRoot = "",
                    Items = new List<OneClickItem>
                    {
                        new()
                        {
                            Kind = OneClickKind.Character,
                            Id = "Mario2",
                            InstalledId = "Mario2",
                            DisplayName = "Fire Mario",
                            AltParentId = "mario",
                            AltKind = CharacterAltsService.AltKindFull,
                            Selected = true
                        }
                    }
                };

                await OneClickReceive.ApplyKeepEditsAsync(root, receipt.Items);

                var alignedDir = Path.Combine(root, "expansions", "character", receipt.Items[0].InstalledId!);
                Assert.False(File.Exists(Path.Combine(alignedDir, "Mario2.swf")));
                Assert.False(File.Exists(Path.Combine(alignedDir, ".orig_mario.ssf")));
                Assert.True(File.Exists(Path.Combine(alignedDir, "mario.ssf")));
                Assert.Equal(new byte[] { 9, 8, 7 }, File.ReadAllBytes(Path.Combine(alignedDir, "mario.ssf")));

                // Standalone case: leftover .orig_* file must be removed.
                File.WriteAllBytes(Path.Combine(alignedDir, ".orig_mario.ssf"), new byte[] { 4, 5, 6 });
                receipt.Items[0].AltKind = null;
                receipt.Items[0].AltParentId = null;
                await OneClickReceive.ApplyKeepEditsAsync(root, receipt.Items);
                Assert.False(File.Exists(Path.Combine(alignedDir, ".orig_mario.ssf")));
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void ClearAlt_ConvertsVanillaSsfToStandaloneSwfWithOwnLinkage()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm_clear_alt_" + Guid.NewGuid().ToString("N"));
            try
            {
                var charDir = Path.Combine(root, "expansions", "character", "Mario2");
                Directory.CreateDirectory(charDir);
                File.WriteAllText(
                    Path.Combine(charDir, "info.json"),
                    "{\"alts\":\"mario\",\"altKind\":\"full\",\"name\":\"Fire Mario\",\"selectFromHead\":\"id=mario pa=318x288\"}");
                var swf = Swf("mario", "", 15);
                File.WriteAllBytes(Path.Combine(charDir, "mario.ssf"), swf);

                CharacterAltsService.ClearAlt(root, charDir);

                Assert.False(File.Exists(Path.Combine(charDir, "mario.ssf")));
                var standaloneSwf = Path.Combine(charDir, "Mario2.swf");
                Assert.True(File.Exists(standaloneSwf));
                var symbols = SwfPackage.SymbolClassMap(File.ReadAllBytes(standaloneSwf));
                Assert.Contains("Mario2", symbols.Keys);

                var info = ExpansionInfo.Load(charDir);
                Assert.Equal("Mario2", info["id"]?.ToString());
                Assert.Null(info["alts"]);
                Assert.Null(info["altKind"]);
                Assert.Equal("id=Mario2 pa=318x288", info["selectFromHead"]?.ToString());
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
    }
}
