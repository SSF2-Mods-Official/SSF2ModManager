using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;
using Xunit.Abstractions;

namespace SSF2ModManager.Tests.Services
{
    public class CharacterAltsTests
    {
        private readonly ITestOutputHelper _out;
        public CharacterAltsTests(ITestOutputHelper output) => _out = output;

        private const string Root = "Alternate Voices Plus (1.4.0.1) - Ver. 2.0.1/";

        [Fact]
        public void PlanAlts_GroupsVariantFolders_SkipsVanillaAndAnnouncer()
        {
            var files = new List<(string, string?, bool)>
            {
                (Root + "Modded/Mario/Mario (Kevin Z. Afghani)/DAT222.ssf", "mario", true),
                (Root + "Modded/Mario/Mario (Charles Martinet)/DAT222.ssf", "mario", true),
                (Root + "Modded/Luigi/Luigi (SSBM)/DAT118.ssf", "luigi", true),
                (Root + "Modded/Luigi/Luigi (SSBM)/DAT170.ssf", "luigi_fx", true),
                (Root + "Modded/Luigi/Luigi (SSBM)/DAT67.ssf", "misc", false),
                (Root + "Modded/Captain Falcon (SSBM)/DAT96.ssf", "captainfalcon", true),
                (Root + "Modded/Announcer + SFX/Announcer (SSBB)/DAT141.ssf", "announcer", false),
                (Root + "Vanilla/Mario/DAT222.ssf", "mario", true),
                ("Other/newguy.ssf", "newguy", true)
            };
            var plan = OneClickReceive.PlanAlts(files, new HashSet<string>(new[] { "mario", "luigi", "captainfalcon" }));

            Assert.Equal(5, plan.Alts.Count);
            Assert.Equal(1, plan.Vanilla);
            Assert.Equal(1, plan.Announcer);
            Assert.Equal(2, plan.Alts.Count(a => a.CharacterId == "luigi"));
            Assert.All(plan.Alts.Where(a => a.CharacterId == "luigi"), a => Assert.Equal(new[] { "luigi" }, a.Files.Select(f => f.ResourceId).ToArray()));
            Assert.DoesNotContain("Other/newguy.ssf", plan.Claimed);
        }

        [Fact]
        public void PlanAlts_RealAlternateVoicesPlusList()
        {
            var list = Path.Combine(Path.GetTempPath(), "gbprobe", "641874-list.txt");
            if (!File.Exists(list))
                return;
            var files = File.ReadAllLines(list)
                .Select(l => l.Split('\t').Last())
                .Where(p => p.EndsWith(".ssf", StringComparison.OrdinalIgnoreCase))
                .Select(p => (p, (string?)("c" + Regex.Match(Path.GetFileName(p), @"\d+").Value), true))
                .ToList();
            var taken = new HashSet<string>(files.Select(f => f.Item2!));
            var plan = OneClickReceive.PlanAlts(files, taken);
            var voices = files.Count(f => AlternateVoicesPlus.ParentId(f.p) != null);
            _out.WriteLine($"files={files.Count} alts={plan.Alts.Count} vanilla={plan.Vanilla} announcer={plan.Announcer} voices={voices}");
            if (voices > 0)
            {
                Assert.Equal(voices, plan.Alts.Count);
                Assert.Contains(plan.Alts, a => a.CharacterId == "shadow");
                Assert.Contains(plan.Alts, a => a.CharacterId == "tails");
            }
            Assert.True(plan.Announcer > 0);
            Assert.DoesNotContain(plan.Alts, a => a.CharacterId == "announcer");
        }

        [Fact]
        public void Install_WritesCharacterPack_InfoJson()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-alts-" + Guid.NewGuid().ToString("N"));
            var src = Path.Combine(shell, "_src");
            Directory.CreateDirectory(src);
            try
            {
                var a = Path.Combine(src, "DAT222.ssf");
                File.WriteAllText(a, "x");
                CharacterAltsService.Install(shell, 641874, "mario", "Mario (Kevin Z. Afghani)", new[] { ("mario", a) }, "Mario (Kevin Z. Afghani)");
                CharacterAltsService.Install(shell, 641874, "mario", null, new[] { ("mario", a) }, "Mario");
                CharacterAltsService.Install(shell, 641874, "mario", "Mario (Kevin Z. Afghani)", new[] { ("mario", a) }, "Mario (Kevin Z. Afghani)");

                Assert.False(File.Exists(CharacterAltsService.IndexPath(shell)));
                var listed = CharacterAltsService.List(shell);
                Assert.Equal(2, listed.Count);
                Assert.All(listed, e => Assert.Equal("mario", e.CharacterId));
                Assert.All(listed, e => Assert.Equal(CharacterAltsService.AltKindFull, e.AltKind));
                Assert.All(listed, e => Assert.False(e.Legacy));
                var named = listed.Single(e => e.Name == "Mario (Kevin Z. Afghani)");
                var info = ExpansionInfo.Load(named.Folder);
                Assert.Equal("mario", (string?)info["alts"]);
                Assert.Equal("full", (string?)info["altKind"]);
                Assert.True(File.Exists(Path.Combine(named.Folder, "mario.ssf"))
                    || Directory.GetFiles(named.Folder, "*.ssf").Length > 0
                    || Directory.GetFiles(named.Folder, "*.swf").Length > 0);
                Assert.Equal(2, CharacterAltsService.Count(shell, "mario"));
            }
            finally
            {
                Directory.Delete(shell, true);
            }
        }

        [Fact]
        public void InstallVoice_CopiesSwf_NoSoundsExport()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-altvoice-" + Guid.NewGuid().ToString("N"));
            var src = Path.Combine(shell, "_src");
            Directory.CreateDirectory(src);
            try
            {
                var a = Path.Combine(src, "voice.swf");
                File.WriteAllText(a, "x");
                var rel = CharacterAltsService.InstallSounds(shell, "mario", a, "Ice Mario", "Ice Mario");
                Assert.StartsWith("character/", rel.Replace('\\', '/'));
                var folder = Path.Combine(ShellWorkspaceService.ExpansionsRoot(shell), rel.Replace('/', Path.DirectorySeparatorChar));
                Assert.True(Directory.Exists(folder));
                Assert.False(Directory.Exists(Path.Combine(folder, "sounds")));
                var info = ExpansionInfo.Load(folder);
                Assert.Equal("mario", (string?)info["alts"]);
                Assert.Equal("full", (string?)info["altKind"]);
                Assert.Equal(true, (bool?)info["shareCostumes"]);
                Assert.Equal(true, (bool?)info["sharePa"]);
                Assert.True(CharacterAltsService.IsAltPack(info));
            }
            finally
            {
                Directory.Delete(shell, true);
            }
        }

        [Fact]
        public void MatchingLinkage_IsFullAlt_AndSharesCostumes()
        {
            var voiceRequest = CharacterAltIdentity.Decide("mario", "Mario", "mario", "Mario", "mario", requestedVoiceOnly: true);
            Assert.True(voiceRequest.IsAlt);
            Assert.Equal("full", voiceRequest.Kind);
            Assert.Equal("mario", voiceRequest.CostumeOwner);
            Assert.Equal("mario", voiceRequest.PaOwner);

            var renamed = CharacterAltIdentity.Decide("mario", "Mario 64", "mario", "Mario", "mario");
            Assert.False(renamed.IsAlt);
            Assert.Equal("full", renamed.Kind);
            Assert.Null(renamed.CostumeOwner);
            Assert.Null(renamed.PaOwner);

            Assert.Equal("tails", AlternateVoicesPlus.ParentId("Vanilla Voices/Tails/Tails (Japanese)/DAT64.ssf"));
            Assert.Equal("shadow", AlternateVoicesPlus.ParentId("DLC Voices/Shadow (MoonarchMezi)/Shadow (Japanese)/DAT64.ssf"));
            Assert.Equal("silverth", AlternateVoicesPlus.ParentId("DLC Voices/Silver (MoonarchMezi)/Silver (Bryce Papenbrook)/silverth.ssf"));
            Assert.Equal("megaman", AlternateVoicesPlus.ParentId("Vanilla Voices/Mega Man/Mega Man (Mega Man 11 Japanese)/character/DAT269-megaman.swf"));
            Assert.Null(AlternateVoicesPlus.ParentId("Vanilla Voices/Announcer + SFX/Announcer (SSBB)/DAT141.ssf"));
            Assert.Null(AlternateVoicesPlus.ParentId("Vanilla Voices/Announcer + SFX/SFX (SSBM)/DAT141.ssf"));
            Assert.Equal("knuckles", AlternateVoicesPlus.ParentId("DLC Voices/Knuckles (Project PS Smash Fan Cut)/Knuckles (Dan Green)/knuckles.ssf"));
            Assert.Equal("Kevin Z. Afghani", AlternateVoicesPlus.VoiceLabel("Mario (Kevin Z. Afghani)"));
            Assert.Equal("Dan Green", AlternateVoicesPlus.VoiceLabel("Knuckles (Dan Green)"));
            Assert.Equal("Mega Man 11 Japanese", AlternateVoicesPlus.VoiceLabel(AlternateVoicesPlus.VoiceFolderName("Vanilla Voices/Mega Man/Mega Man (Mega Man 11 Japanese)/character/DAT269-megaman.swf")));
        }

        [Fact]
        public void ClassifyArchive_AlternateVoicesPlus_UsesKnownList()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-avp-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var zip = Path.Combine(dir, "alternate_voices_plus.zip");
            try
            {
                using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    void Add(string name)
                    {
                        var entry = archive.CreateEntry(name);
                        using var w = new StreamWriter(entry.Open());
                        w.Write("not-a-swf");
                    }
                    Add("Alternate Voices Plus/Vanilla Voices/Mario (Kevin Z. Afghani)/DAT357.ssf");
                    Add("Alternate Voices Plus/Vanilla Voices/Tails/Tails (Japanese)/DAT64.ssf");
                    Add("Alternate Voices Plus/DLC Voices/Shadow (MoonarchMezi)/Shadow (Japanese)/DAT64.ssf");
                    Add("Alternate Voices Plus/DLC Voices/Silver (MoonarchMezi)/Silver (Quinton Flynn)/silverth.ssf");
                    Add("Alternate Voices Plus/Vanilla Voices/Mega Man/Mega Man (Mega Man 11 Japanese)/character/DAT269-megaman.swf");
                    Add("Alternate Voices Plus/Vanilla Voices/Announcer + SFX/Announcer (SSBB)/DAT141.ssf");
                    Add("Alternate Voices Plus/Vanilla Voices/Announcer + SFX/Announcer + SFX (SSBM)/DAT141.ssf");
                    Add("Alternate Voices Plus/Vanilla Voices/Announcer + SFX/SFX (SSBM)/DAT141.ssf");
                    Add("Alternate Voices Plus/Vanilla Voices/Luigi (Classic)/DAT118.ssf");
                    Add("Alternate Voices Plus/Vanilla Voices/Luigi (Classic)/DAT170.ssf");
                }
                var receipt = OneClickReceive.ClassifyArchive(zip);
                var alts = receipt.Items.Where(i => i.Kind == OneClickKind.Alt).ToList();
                var audio = receipt.Items.Where(i => i.Kind == OneClickKind.AudioPack).ToList();
                Assert.Equal(7, alts.Count);
                Assert.Equal("Kevin Z. Afghani", alts.Single(i => i.Id == "mario").DisplayName);
                Assert.Equal("tails", alts.Single(i => i.DisplayName == "Japanese" && i.Id == "tails").Id);
                Assert.Equal("shadow", alts.Single(i => i.DisplayName == "Japanese" && i.Id == "shadow").Id);
                Assert.Equal("Quinton Flynn", alts.Single(i => i.Id == "silverth").DisplayName);
                Assert.Equal("Mega Man 11 Japanese", alts.Single(i => i.Id == "megaman").DisplayName);
                Assert.Contains(alts, i => i.Id == "luigi" && i.DisplayName == "Classic");
                Assert.Contains(alts, i => i.Id == "luigi" && i.DisplayName != "Classic");
                Assert.Contains(audio, i => i.Id == "announcer/SSBB");
                Assert.Contains(audio, i => i.Id == "announcer/SSBM");
                Assert.Contains(audio, i => i.Id == "sfx/SSBM" && i.RelativePath.Contains("SFX (SSBM)", StringComparison.OrdinalIgnoreCase));
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void ClassifyArchive_AlternateVoicesPlus_PrefersVoicesPlusJson()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-avpjson-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            var zip = Path.Combine(dir, "alternate_voices_plus.zip");
            try
            {
                using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
                {
                    void Add(string name, string body)
                    {
                        var entry = archive.CreateEntry(name);
                        using var w = new StreamWriter(entry.Open());
                        w.Write(body);
                    }
                    Add("pack/voicesplus.json",
                        "[{\"character\":\"wario\",\"path\":\"pack/Custom (New Voice)/DAT999.ssf\",\"name\":\"New Voice\"}]");
                    Add("pack/Custom (New Voice)/DAT999.ssf", "not-a-swf");
                    Add("pack/Vanilla Voices/Announcer (Skip)/DAT141.ssf", "not-a-swf");
                }
                var receipt = OneClickReceive.ClassifyArchive(zip);
                Assert.Single(receipt.Items);
                Assert.Equal("wario", receipt.Items[0].Id);
                Assert.Equal("New Voice", receipt.Items[0].DisplayName);
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void NameFromFolder_RepeatOfCharacterIsUnnamed()
        {
            Assert.Equal("Mario (Kevin Z. Afghani)", CharacterAltsService.NameFromFolder("Mario (Kevin Z. Afghani)", "mario"));
            Assert.Null(CharacterAltsService.NameFromFolder("Mario", "mario"));
            Assert.Null(CharacterAltsService.NameFromFolder("DAT222", "mario"));
            Assert.Null(CharacterAltsService.NameFromFolder("SSF2 Beta", "wario"));
            Assert.Null(CharacterAltsService.NameFromFolder("Sandbox", "wario"));
            Assert.Equal("Captain Falcon (SSBM)", CharacterAltsService.NameFromFolder("Captain Falcon (SSBM)", "captainfalcon"));
        }

        [Fact]
        public void DefaultName_GenericFolder_OnlyAlt_TakesModName()
        {
            var alt = new OneClickItem { Kind = OneClickKind.Alt, Id = "wario", OriginalName = "SSF2 Beta", Selected = true };
            var receipt = new OneClickReceipt { Items = { alt } };
            Assert.Equal("Wario Man", OneClickReceive.DefaultDisplayName(receipt, alt, "Wario Man"));
        }

        [Fact]
        public void List_And_Remove()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-alts-" + Guid.NewGuid().ToString("N"));
            var src = Path.Combine(shell, "_src");
            Directory.CreateDirectory(src);
            try
            {
                var a = Path.Combine(src, "DAT7.ssf");
                File.WriteAllText(a, "x");
                CharacterAltsService.Install(shell, 700684, "wario", "Wario Man", new[] { ("wario", a) }, "SSF2 Beta");
                var entry = Assert.Single(CharacterAltsService.List(shell));
                Assert.Equal("Wario Man", entry.Name);
                CharacterAltsService.Remove(shell, entry.Folder);
                Assert.Empty(CharacterAltsService.List(shell));
                Assert.False(Directory.Exists(entry.Folder));
                Assert.Equal(0, CharacterAltsService.Count(shell, "wario"));
            }
            finally
            {
                Directory.Delete(shell, true);
            }
        }

        [Fact]
        public void Update_ChangesNameAndScope()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-altupd-" + Guid.NewGuid().ToString("N"));
            var src = Path.Combine(shell, "_src");
            Directory.CreateDirectory(src);
            try
            {
                var a = Path.Combine(src, "DAT7.ssf");
                File.WriteAllText(a, "x");
                CharacterAltsService.Install(shell, 0, "wario", "Old", new[] { ("wario", a) }, "folder");
                var entry = Assert.Single(CharacterAltsService.List(shell));
                Assert.Equal("all", entry.Scope);
                CharacterAltsService.Update(shell, entry.Folder, "New Name", "costume", 3);
                entry = Assert.Single(CharacterAltsService.List(shell));
                Assert.Equal("New Name", entry.Name);
                Assert.Equal("costume", entry.Scope);
                Assert.Equal(3, entry.Costume);
                var info = ExpansionInfo.Load(entry.Folder);
                Assert.Equal("costume", (string?)info["scope"]);
                Assert.Equal(3, (int?)info["costume"]);
            }
            finally
            {
                Directory.Delete(shell, true);
            }
        }
    }
}
