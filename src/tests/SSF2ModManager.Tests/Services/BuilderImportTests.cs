using System;
using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class BuilderImportTests
    {
        [Fact]
        public void Match_Accepts_A_NineB_Folder_And_Refuses_It_On_Sandbox()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-builder-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "data"));
            File.WriteAllBytes(Path.Combine(root, "SSF2.exe"), new byte[] { 0 });
            File.WriteAllBytes(Path.Combine(root, "data", "DAT0.ssf"), new byte[] { 0 });
            try
            {
                var match = BuilderImportService.Match(Path.Combine(root, "data"), BuilderKind.NineB);
                match.Should().NotBeNull();
                match!.Root.Should().Be(root);
                BuilderImportService.Match(root, BuilderKind.Sandbox).Should().BeNull();
                BuilderImportService.RejectMessage(root, BuilderKind.Sandbox)
                    .Should().Contain("0.9b");
            }
            finally
            {
                Directory.Delete(root, recursive: true);
            }
        }

        [Fact]
        public void PreferStages_Keeps_The_Beta_File_And_The_Named_File()
        {
            var rows = new List<BuilderFile>
            {
                new() { Id = "battlefield", DisplayName = "9b", Timeline = true, PackedDat = false, Path = "a.ssf" },
                new() { Id = "battlefield", DisplayName = "beta", Timeline = false, PackedDat = false, Path = "b.ssf" },
                new() { Id = "finaldestination", DisplayName = "packed", Timeline = true, PackedDat = true, Path = "DAT1.ssf" },
                new() { Id = "finaldestination", DisplayName = "named", Timeline = true, PackedDat = false, Path = "Final Destination.ssf" }
            };
            var kept = BuilderImportService.PreferStages(rows);
            kept.Should().HaveCount(2);
            kept.Should().Contain(row => row.Id == "battlefield" && row.DisplayName == "beta");
            kept.Should().Contain(row => row.Id == "finaldestination" && row.DisplayName == "named");
        }

        [Fact]
        public void CopyCharacterSidecars_Renames_Portrait_And_Announcer()
        {
            var source = Path.Combine(Path.GetTempPath(), "ssf2mm-side-src-" + Guid.NewGuid().ToString("N"));
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-side-dst-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(dest);
            File.WriteAllBytes(Path.Combine(source, "portrait.png"), new byte[] { 1 });
            File.WriteAllBytes(Path.Combine(source, "annuncer.mp3"), new byte[] { 2 });
            File.WriteAllBytes(Path.Combine(source, "costumes.as"), new byte[] { 3 });
            File.WriteAllBytes(Path.Combine(source, "render.png"), new byte[] { 4 });
            try
            {
                BuilderImportService.CopyCharacterSidecars(source, dest).Should().Be(2);
                File.Exists(Path.Combine(dest, "PA.png")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "announcer.mp3")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "costumes.as")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "render.png")).Should().BeFalse();
            }
            finally
            {
                Directory.Delete(source, recursive: true);
                Directory.Delete(dest, recursive: true);
            }
        }

        [Fact]
        public void InstallUsableCharacterSidecars_Merges_Metal_Into_CostumesJson()
        {
            var source = Path.Combine(Path.GetTempPath(), "ssf2mm-use-src-" + Guid.NewGuid().ToString("N"));
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-use-dst-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(dest);
            File.WriteAllBytes(Path.Combine(source, "portrait.png"), new byte[] { 1, 2, 3 });
            File.WriteAllText(Path.Combine(source, "costumes.as"),
                "_loc1_[\"len\"].push({\"info\":\"base\",\"base\":true,\"paletteSwap\":{\"colors\":[1],\"replacements\":[2]}});");
            File.WriteAllText(Path.Combine(source, "metal.as"),
                "{\"paletteSwap\":{\"colors\":[9],\"replacements\":[8]}}");
            File.WriteAllBytes(Path.Combine(source, "render.png"), new byte[] { 9 });
            try
            {
                BuilderImportService.InstallUsableCharacterSidecars(source, dest).Should().BeGreaterThan(0);
                File.Exists(Path.Combine(dest, "PA.png")).Should().BeFalse();
                // Invalid render.png bytes are ignored; real render seeds trimmed select_src.
                File.Exists(Path.Combine(dest, "assets", "select_src.png")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "assets", "render.png")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "metal.as")).Should().BeFalse();
                var json = File.ReadAllText(Path.Combine(dest, "costumes.json"));
                json.Should().Contain("\"metal\"");
                json.Should().Contain("\"costumes\"");
                // Workshop info= labels would hide alts on the CSS strip (isCustomCostume).
                json.Should().NotContain("\"info\"");
            }
            finally
            {
                Directory.Delete(source, recursive: true);
                Directory.Delete(dest, recursive: true);
            }
        }

        [Fact]
        public void WriteUsableCostumesJson_SandboxJsonCostumesAs_KeepsPalettesAndMetal()
        {
            // Sandbox workshop costumes.as is often a JSON array (not .push ActionScript).
            var source = Path.Combine(Path.GetTempPath(), "ssf2mm-jsonas-src-" + Guid.NewGuid().ToString("N"));
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-jsonas-dst-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(source);
            Directory.CreateDirectory(dest);
            File.WriteAllText(Path.Combine(source, "costumes.as"),
                "[{\"base\":true,\"paletteSwap\":{\"colors\":[-185,-1],\"replacements\":[-2,-3]},\"paletteSwapPA\":{\"colors\":[-4],\"replacements\":[-5]}},{\"team\":\"red\",\"paletteSwap\":{\"colors\":[1],\"replacements\":[2]},\"paletteSwapPA\":{\"colors\":[3],\"replacements\":[4]}}]");
            File.WriteAllText(Path.Combine(source, "metal.as"),
                "{\"paletteSwap\":{\"colors\":[9],\"replacements\":[8]}}");
            try
            {
                BuilderImportService.WriteUsableCostumesJson(source, dest).Should().BeTrue();
                var tok = Newtonsoft.Json.Linq.JToken.Parse(File.ReadAllText(Path.Combine(dest, "costumes.json")));
                var list = tok["costumes"] as Newtonsoft.Json.Linq.JArray
                           ?? tok as Newtonsoft.Json.Linq.JArray;
                list.Should().NotBeNull();
                list!.Count.Should().Be(2);
                list[0]!["paletteSwap"]!["colors"]!.Count().Should().Be(2);
                tok["metal"].Should().NotBeNull();
                // Must not look like soft-extract AdjustColor backfill (empty colors + hue).
                list[0]!["hue"].Should().BeNull();
            }
            finally
            {
                Directory.Delete(source, recursive: true);
                Directory.Delete(dest, recursive: true);
            }
        }

        [Fact]
        public void WriteUsableCostumesJson_DioWorkshop_WhenPresent()
        {
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var source = Path.Combine(shell, "expansions", "install", "ssf2-sandbox-overhaul", "workshop", "character", "Dio Brando");
            if (!File.Exists(Path.Combine(source, "costumes.as")))
                return;
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-dio-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dest);
            try
            {
                BuilderImportService.InstallUsableCharacterSidecars(source, dest).Should().BeGreaterThan(0);
                File.Exists(Path.Combine(dest, "PA.png")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "assets", "select_src.png")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "announcer.mp3")).Should().BeTrue();
                var tok = Newtonsoft.Json.Linq.JToken.Parse(File.ReadAllText(Path.Combine(dest, "costumes.json")));
                var list = tok["costumes"] as Newtonsoft.Json.Linq.JArray ?? tok as Newtonsoft.Json.Linq.JArray;
                list.Should().NotBeNull();
                list!.Count.Should().BeGreaterThan(5);
                ((int)list[0]!["paletteSwap"]!["colors"]!.Count()).Should().BeGreaterThan(10);
                tok["metal"].Should().NotBeNull();
            }
            finally
            {
                Directory.Delete(dest, recursive: true);
            }
        }

        /// <summary>Set SSF2MM_REAPPLY_SIDECARS=1 to refresh live Shell expansion folders from workshop.</summary>
        [Fact]
        public void Reapply_Workshop_Sidecars_To_Shell_When_Env_Set()
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("SSF2MM_REAPPLY_SIDECARS"), "1", StringComparison.Ordinal))
                return;
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var ws = Path.Combine(shell, "expansions", "install", "ssf2-sandbox-overhaul", "workshop", "character");
            var root = Path.Combine(shell, "expansions", "character");
            if (!Directory.Exists(ws) || !Directory.Exists(root))
                return;
            var applied = 0;
            foreach (var dir in Directory.GetDirectories(ws))
            {
                var name = Path.GetFileName(dir);
                var dest = Path.Combine(root, name);
                if (!Directory.Exists(dest))
                    continue;
                BuilderImportService.InstallUsableCharacterSidecars(dir, dest).Should().BeGreaterThan(0);
                // Announcer belongs at pack root (not assets/).
                var assetsAnn = Path.Combine(dest, "assets", "announcer.mp3");
                var rootAnn = Path.Combine(dest, "announcer.mp3");
                if (File.Exists(assetsAnn) && !File.Exists(rootAnn))
                    File.Move(assetsAnn, rootAnn);
                applied++;
            }
            applied.Should().BeGreaterThan(0);
        }

        [Fact]
        public void List_Reads_The_Local_Builder_Folders()
        {
            var nine = Environment.GetEnvironmentVariable("SSF2_NINEB_ROOT");
            if (string.IsNullOrWhiteSpace(nine) || !Directory.Exists(nine))
                return;
            var match = BuilderImportService.Match(nine, BuilderKind.NineB);
            match.Should().NotBeNull();
            var characters = BuilderImportService.List(match!, true);
            var stages = BuilderImportService.List(match!, false);
            characters.Count.Should().BeGreaterThan(20);
            stages.Count.Should().BeGreaterThan(40);
            characters.Should().OnlyContain(row => !string.IsNullOrWhiteSpace(row.Id));
            stages.Should().OnlyContain(row => !string.IsNullOrWhiteSpace(row.Id));
            var nineBattlefield = stages.Single(row => row.Id == "battlefield");
            nineBattlefield.DisplayName.Should().Be("Battlefield");
            var ninePortrait = Path.Combine(Path.GetTempPath(), "ssf2mm-nine-battlefield.png");
            BuilderImportService.WriteStagePortrait(nineBattlefield, ninePortrait).Should().BeTrue();
            new FileInfo(ninePortrait).Length.Should().BeGreaterThan(100);

            var fmc9 = Environment.GetEnvironmentVariable("SSF2_FMC9_ROOT");
            if (!string.IsNullOrWhiteSpace(fmc9) && Directory.Exists(fmc9))
            {
                var fmc = BuilderImportService.Match(fmc9, BuilderKind.FmcNineB);
                fmc.Should().NotBeNull();
                BuilderImportService.List(fmc!, true).Count.Should().BeGreaterThan(0);
                var fmcStages = BuilderImportService.List(fmc!, false);
                fmcStages.Count.Should().BeGreaterThan(0);
                var fmcBattlefield = fmcStages.Single(row => row.Id == "battlefield");
                fmcBattlefield.DisplayName.Should().Be("Battlefield");
                fmcBattlefield.PortraitSymbol.Should().Be("battlefield_stage_select");
                var fmcPortrait = Path.Combine(Path.GetTempPath(), "ssf2mm-fmc-battlefield.png");
                BuilderImportService.WriteStagePortrait(fmcBattlefield, fmcPortrait).Should().BeTrue();
                new FileInfo(fmcPortrait).Length.Should().BeGreaterThan(100);
            }

            var fmcBeta = Environment.GetEnvironmentVariable("SSF2_FMC_BETA_ROOT");
            if (!string.IsNullOrWhiteSpace(fmcBeta) && Directory.Exists(fmcBeta))
            {
                var beta = BuilderImportService.Match(fmcBeta, BuilderKind.FmcBeta);
                beta.Should().NotBeNull();
                BuilderImportService.List(beta!, true).Count.Should().BeGreaterThan(0);
                BuilderImportService.List(beta!, false).Count.Should().BeGreaterThan(0);
            }

            var sandbox = Environment.GetEnvironmentVariable("SSF2_SANDBOX_ROOT");
            if (!string.IsNullOrWhiteSpace(sandbox) && Directory.Exists(sandbox))
            {
                var box = BuilderImportService.Match(sandbox, BuilderKind.Sandbox);
                box.Should().NotBeNull();
                BuilderImportService.List(box!, true).Count.Should().BeGreaterThan(0);
                BuilderImportService.List(box!, false).Count.Should().BeGreaterThan(0);
            }
        }

        [Fact]
        public void Portrait_Keeps_The_Stage_Picture()
        {
            var menu = Environment.GetEnvironmentVariable("SSF2_FMC_MENU_SWF");
            if (string.IsNullOrWhiteSpace(menu) || !File.Exists(menu))
                return;
            var bytes = File.ReadAllBytes(menu);
            var bomb = StageBackdrop.ComposeSymbol(bytes, "bombfactory_stage_select");
            bomb.Should().NotBeNull();
            bomb!.Value.Width.Should().BeGreaterThan(300);
            var bus = StageBackdrop.ComposeSymbol(bytes, "fortnitebus_stage_select");
            bus.Should().NotBeNull();
            bus!.Value.Width.Should().BeGreaterThan(300);
        }
    }
}
