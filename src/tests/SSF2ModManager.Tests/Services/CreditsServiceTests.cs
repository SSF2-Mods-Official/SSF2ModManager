using System;
using System.IO;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Models;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CreditsServiceTests
    {
        [Fact]
        public void StandingCredits_AddsIdkAndOriginalPaletteMaker()
        {
            var notes = CreditsService.StandingCredits("");
            notes.Should().Contain("IDK — David (stariwinkle)");
            notes.Should().Contain("Palette Maker (original) — VAL");
            notes.Should().Contain("Discord Presence — Jotardo");
            notes.Should().Contain("Testers — Berd, Brayxen075, ComicalTNM, Haitam, LHG, MedK, PH || Smash Fan");
            var page = CreditsService.GeneralCreditsText();
            page.Should().Contain("Created by MasterWex");
            page.Should().Contain("Discord Presence — Jotardo");
            page.Should().Contain("Palette Maker (original) — VAL");
        }

        [Fact]
        public void StandingCredits_DoesNotDuplicate()
        {
            var once = CreditsService.StandingCredits("# Add freeform credits below this line.");
            var twice = CreditsService.StandingCredits(once);
            twice.Should().Be(once);
        }

        [Fact]
        public void FormatCreditsLine_SupportsBothGameBananaShapesAndDeduplicates()
        {
            var csvShape = JObject.Parse(@"{
                ""Contributors"": [
                    [""DemoGamerX"", ""Creator"", 4816224, """"],
                    [""Eleven"", ""Audio"", 0, """"],
                    [""Nickxell"", ""SSBU SFX"", 1886262, """"]
                ],
                ""Special Thanks"": [
                    [""justwex"", ""Creator of SSF2 Mod Manager"", 4124938, """"]
                ]
            }");
            var modCsv = new GameBananaMod
            {
                Submitter = new GameBananaSubmitter { Name = "DemoGamerX" },
                CreditsRaw = csvShape
            };
            modCsv.FormatCreditsLine().Should().Be("DemoGamerX, Eleven, Nickxell, justwex");

            var profileShape = JArray.Parse(@"[
                {
                    ""_sGroupName"": ""Contributors"",
                    ""_aAuthors"": [
                        { ""_sName"": ""DemoGamerX"" },
                        { ""_sName"": ""MoonarchMezi"" }
                    ]
                }
            ]");
            var modProfile = new GameBananaMod
            {
                Submitter = new GameBananaSubmitter { Name = "DemoGamerX" },
                CreditsRaw = profileShape
            };
            modProfile.FormatCreditsLine().Should().Be("DemoGamerX, MoonarchMezi");
        }

        [Fact]
        public void Scan_CollapsesVoicesPlusIntoSingleLineAndPreservesGbCredits()
        {
            var root = Path.Combine(Path.GetTempPath(), "credits-avp-test-" + Guid.NewGuid().ToString("N"));
            try
            {
                var c1 = Path.Combine(root, "expansions", "character", "mario Kevin Z. Afghani");
                var c2 = Path.Combine(root, "expansions", "announcer", "SSBU");
                var c3 = Path.Combine(root, "expansions", "sfx", "SSBM");
                var other = Path.Combine(root, "expansions", "character", "Shadow");
                Directory.CreateDirectory(c1);
                Directory.CreateDirectory(c2);
                Directory.CreateDirectory(c3);
                Directory.CreateDirectory(other);

                File.WriteAllText(Path.Combine(c1, "info.json"), @"{""name"":""Mario (Kevin Z. Afghani)"",""creator"":""DemoGamerX"",""gbCredits"":""DemoGamerX, Eleven, justwex"",""gamebanana"":641874}");
                File.WriteAllText(Path.Combine(c2, "info.json"), @"{""name"":""SSBU"",""creator"":""DemoGamerX"",""gamebanana"":641874}");
                File.WriteAllText(Path.Combine(c3, "info.json"), @"{""name"":""SSBM"",""creator"":""DemoGamerX"",""gamebanana"":641874}");
                File.WriteAllText(Path.Combine(other, "info.json"), @"{""name"":""Shadow"",""creator"":""SomeAuthor""}");

                var entries = CreditsService.Scan(root);
                entries.Should().HaveCount(2);

                var avp = entries.Should().ContainSingle(e => e.Name == "Alternate Voices Plus").Subject;
                avp.Creator.Should().Be("DemoGamerX, Eleven, justwex");
                avp.RelativePath.Should().Be("3 packs");
                avp.GameBananaModId.Should().Be(AlternateVoicesPlus.GameBananaModId);
                avp.HasFullGbCredits.Should().BeTrue();

                entries.Should().ContainSingle(e => e.Name == "Shadow" && e.Creator == "SomeAuthor");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }
    }
}
