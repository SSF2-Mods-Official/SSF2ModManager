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
                BuilderImportService.CopyCharacterSidecars(source, dest).Should().Be(3);
                File.Exists(Path.Combine(dest, "PA.png")).Should().BeTrue();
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
                File.Exists(Path.Combine(dest, "PA.png")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "assets", "select_src.png")).Should().BeTrue();
                File.Exists(Path.Combine(dest, "render.png")).Should().BeFalse();
                File.Exists(Path.Combine(dest, "metal.as")).Should().BeFalse();
                var json = File.ReadAllText(Path.Combine(dest, "costumes.json"));
                json.Should().Contain("\"metal\"");
                json.Should().Contain("\"costumes\"");
            }
            finally
            {
                Directory.Delete(source, recursive: true);
                Directory.Delete(dest, recursive: true);
            }
        }

        [Fact]
        public void List_Reads_The_Local_Builder_Folders()
        {
            var nine = @"C:\Users\glwex\Downloads\temp\SSF2DemoV0_9b1982";
            if (!Directory.Exists(nine))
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

            var fmc9 = @"C:\Users\glwex\Downloads\temp\Public-FMC-main\Public-FMC-main";
            if (Directory.Exists(fmc9))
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

            var fmcBeta = @"C:\Users\glwex\Downloads\temp\SSF2 Beta FMC v1";
            if (Directory.Exists(fmcBeta))
            {
                var beta = BuilderImportService.Match(fmcBeta, BuilderKind.FmcBeta);
                beta.Should().NotBeNull();
                BuilderImportService.List(beta!, true).Count.Should().BeGreaterThan(0);
                BuilderImportService.List(beta!, false).Count.Should().BeGreaterThan(0);
            }

            var sandbox = @"C:\Users\glwex\Downloads\Modding\ssf2-sandbox-overhaul-full-u1 -public";
            if (Directory.Exists(sandbox))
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
            var menu = @"C:\Users\glwex\Downloads\temp\Public-FMC-main\Public-FMC-main\FMC\data\menu\menu_modes.swf";
            File.Exists(menu).Should().BeTrue();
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
