using System.IO;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SandboxFmcPackServiceTests
    {
        private static string? Fmc => Environment.GetEnvironmentVariable("SSF2_FMC_BETA_ROOT");
        private static string? Sandbox => Environment.GetEnvironmentVariable("SSF2_SANDBOX_ROOT");
        private static string? MatzZip
        {
            get
            {
                var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
                return string.IsNullOrWhiteSpace(shell)
                    ? null
                    : Path.Combine(shell, "expansions", "install", "matz-sandbox.zip");
            }
        }

        private static string? FmcInstallPack
        {
            get
            {
                var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
                return string.IsNullOrWhiteSpace(shell)
                    ? null
                    : Path.Combine(shell, "expansions", "install", "SSF2 Beta FMC v1");
            }
        }

        [Fact]
        public void TryDetect_ThreeBuilds()
        {
            if (!string.IsNullOrWhiteSpace(Fmc) && Directory.Exists(Fmc))
                SandboxFmcPackService.TryDetect(Fmc).Should().Be(SandboxFmcPackService.PackKind.FmcBeta);
            if (!string.IsNullOrWhiteSpace(Sandbox) && Directory.Exists(Sandbox))
                SandboxFmcPackService.TryDetect(Sandbox).Should().Be(SandboxFmcPackService.PackKind.Sandbox);
            if (!string.IsNullOrWhiteSpace(MatzZip) && File.Exists(MatzZip))
                SandboxFmcPackService.TryDetect(MatzZip).Should().Be(SandboxFmcPackService.PackKind.Sandbox);
        }

        [Fact]
        public void ClassifyArchive_Matz_IsSinglePackRow()
        {
            if (string.IsNullOrWhiteSpace(MatzZip) || !File.Exists(MatzZip))
                return;
            var receipt = OneClickReceive.ClassifyArchive(MatzZip);
            receipt.Items.Should().ContainSingle();
            receipt.Items[0].Kind.Should().Be(OneClickKind.Pack);
            receipt.Items[0].Id.Should().Be("sandbox-pack");
            receipt.IsPack.Should().BeTrue();
        }

        [Fact]
        public void TryClassifySwf_V9BKnuckles_IsCharacter()
        {
            var sample = Path.Combine(Path.GetTempPath(), "ssf2mm-loose-sample", "V9BKnuckles.swf");
            if (!File.Exists(sample))
                return;
            var item = OneClickReceive.TryClassifySwf(sample);
            item.Should().NotBeNull();
            item!.Kind.Should().Be(OneClickKind.Character);
            item.Id.Should().Be("knuckles");
        }

        [Fact]
        public void FindFmcCharCostumeAs_Matches_Gohan_Chickenz()
        {
            var pack = FmcInstallPack;
            if (string.IsNullOrWhiteSpace(pack) || !Directory.Exists(Path.Combine(pack, "assets", "char_costume")))
                return;
            var hit = BuilderImportService.FindFmcCharCostumeAs(pack, "gohan", "gohan_ChickenZ.swf");
            hit.Should().NotBeNull();
            Path.GetFileName(hit!).Should().Be("gohan_chickenz.as");
            var exact = BuilderImportService.FindFmcCharCostumeAs(pack, "mmzero", null);
            exact.Should().NotBeNull();
            Path.GetFileName(exact!).Should().Be("mmzero.as");
        }

        [Fact]
        public void InstallFmcCharCostume_Writes_Palette_CostumesJson()
        {
            var pack = FmcInstallPack;
            if (string.IsNullOrWhiteSpace(pack) || !Directory.Exists(Path.Combine(pack, "assets", "char_costume")))
                return;
            var dest = Path.Combine(Path.GetTempPath(), "ssf2mm-fmc-cos-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dest);
            try
            {
                BuilderImportService.InstallFmcCharCostume(pack, "gohan", dest, "gohan_ChickenZ.swf")
                    .Should().BeTrue();
                var json = File.ReadAllText(Path.Combine(dest, "costumes.json"));
                json.Length.Should().BeGreaterThan(5000);
                json.Should().Contain("paletteSwap");
                json.Should().NotContain("\"info\"");
            }
            finally
            {
                try { Directory.Delete(dest, true); } catch { }
            }
        }

        [Fact]
        public void PackRowDisplayName_Prefers_Mappings_Name()
        {
            var row = JObject.Parse(
                "{\"name\":\"Training Room (Project M)\",\"file\":\"trainingroompm_Draco.ssf\"}");
            SandboxFmcPackService.PackRowDisplayName(row, "trainingroompm")
                .Should().Be("Training Room (Project M)");
            SandboxFmcPackService.PackRowDisplayName(new JObject(), "trainingroompm")
                .Should().Be("trainingroompm");
        }

        [Fact]
        public void MissingStagePreviewIds_Lists_Folders_Without_Png()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-soft-" + Guid.NewGuid().ToString("N"));
            var stages = Path.Combine(shell, "expansions", "stages");
            var a = Path.Combine(stages, "Alpha");
            var b = Path.Combine(stages, "Beta");
            Directory.CreateDirectory(a);
            Directory.CreateDirectory(b);
            File.WriteAllText(Path.Combine(a, "info.json"), "{\"id\":\"alpha\"}");
            File.WriteAllText(Path.Combine(b, "info.json"), "{\"id\":\"beta\"}");
            File.WriteAllBytes(Path.Combine(a, "stagepreview.png"), new byte[] { 1, 2, 3 });
            try
            {
                var missing = SoftExtractService.MissingStagePreviewIds(shell, new[] { "Alpha", "Beta" });
                missing.Should().Contain(s => s.Equals("Beta", StringComparison.OrdinalIgnoreCase));
                missing.Should().NotContain(s => s.Equals("Alpha", StringComparison.OrdinalIgnoreCase));
                SoftExtractService.ResolveStageResourceId(shell, "Beta").Should().Be("beta");
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public void ExpandKeepItemsFromPlaced_Replaces_Pack_Rows()
        {
            var receipt = new OneClickReceipt
            {
                Items =
                {
                    new OneClickItem
                    {
                        Kind = OneClickKind.Pack,
                        Id = "sandbox-pack",
                        InstalledId = "sandbox-pack",
                        Selected = true
                    }
                }
            };
            var placed = new List<(OneClickKind Kind, string Id)>
            {
                (OneClickKind.Character, "Knuckles"),
                (OneClickKind.Stage, "Windy Hill"),
                (OneClickKind.Alt, "character/Mario (pack)"),
                (OneClickKind.Pack, "sandbox-pack")
            };
            var keep = OneClickReceive.ExpandKeepItemsFromPlaced(@"C:\no-shell", receipt, placed);
            keep.Should().HaveCount(3);
            keep.Select(i => i.Kind).Should().Equal(
                OneClickKind.Character, OneClickKind.Stage, OneClickKind.Alt);
            keep.Should().OnlyContain(i => !string.IsNullOrWhiteSpace(i.InstalledId));
            receipt.Items.Should().HaveCount(3);
            receipt.Items.Should().NotContain(i => i.Kind == OneClickKind.Pack);
        }

        [Fact]
        public void FilterKeepNeedsNaming_Drops_Proper_Display_Names()
        {
            var shell = Path.Combine(Path.GetTempPath(), "ssf2mm-keep-name-" + Guid.NewGuid().ToString("N"));
            try
            {
                var stages = Path.Combine(shell, "expansions", "stages");
                var named = Path.Combine(stages, "Chunin Exams Stage");
                var placeholder = Path.Combine(stages, "chunin");
                Directory.CreateDirectory(named);
                Directory.CreateDirectory(placeholder);
                File.WriteAllText(Path.Combine(named, "info.json"),
                    """{"id":"chunin","name":"Chunin Exams Stage","type":"Stage"}""");
                File.WriteAllText(Path.Combine(placeholder, "info.json"),
                    """{"id":"chunin2","name":"chunin2","type":"Stage"}""");

                var receipt = new OneClickReceipt();
                var items = new List<OneClickItem>
                {
                    new()
                    {
                        Kind = OneClickKind.Stage,
                        Id = "Chunin Exams Stage",
                        InstalledId = "Chunin Exams Stage",
                        DisplayName = "Chunin Exams Stage",
                        Selected = true
                    },
                    new()
                    {
                        Kind = OneClickKind.Stage,
                        Id = "chunin",
                        InstalledId = "chunin",
                        DisplayName = "chunin2",
                        Selected = true
                    }
                };
                var need = OneClickReceive.FilterKeepNeedsNaming(shell, receipt, items);
                need.Should().HaveCount(1);
                need[0].InstalledId.Should().Be("chunin");
                receipt.Items.Should().HaveCount(1);
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        [Fact]
        public void TryDetect_WrappedFolder_IgnoresMacOsx()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-wrap-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(root, "__MACOSX", "Project PS (Public)"));
                Directory.CreateDirectory(Path.Combine(root, "Project PS (Public)", "data", "character"));
                Directory.CreateDirectory(Path.Combine(root, "Project PS (Public)", "data", "stage"));
                SandboxFmcPackService.TryDetect(root).Should().Be(SandboxFmcPackService.PackKind.FmcNineB);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { }
            }
        }

        [Fact]
        public void ListPartnerCandidates_Uses_Ssf2_Roster_Not_Ultimate()
        {
            var fakeShell = Path.Combine(Path.GetTempPath(), "ssf2mm-partners-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(fakeShell);
                var list = ClassicUniverses.ListPartnerCandidates(fakeShell);
                list.Should().Contain(new[] { "goku", "naruto", "ichigo", "luffy", "lloyd", "blackmage", "bomberman", "chibirobo", "isaac", "krystal", "rayman", "bandanadee", "waluigi", "sandbag" });
                list.Should().NotContain(new[] { "steve", "sephiroth", "pyra", "mythra", "kazuya", "byleth", "minmin", "inkling", "joker" });
            }
            finally
            {
                try { Directory.Delete(fakeShell, true); } catch { }
            }
        }

        [Fact]
        public void ListParentChoices_Excludes_NonRoster_And_BatchIds()
        {
            var fakeShell = Path.Combine(Path.GetTempPath(), "ssf2mm-parents-" + Guid.NewGuid().ToString("N"));
            try
            {
                Directory.CreateDirectory(Path.Combine(fakeShell, "data", "misc"));
                File.WriteAllText(Path.Combine(fakeShell, "data", "misc", "mappings.json"),
                    """{"character":{"mario":{"name":"Mario"},"empty1":{"name":"empty1"},"masterhand":{"name":"Master Hand"}}}""");
                Directory.CreateDirectory(Path.Combine(fakeShell, "expansions", "character", "Silver"));
                File.WriteAllText(Path.Combine(fakeShell, "expansions", "character", "Silver", "info.json"),
                    """{"id":"silverth","name":"Silver"}""");

                var all = CharacterAltIdentity.ListParentChoices(fakeShell);
                all.Select(x => x.Id).Should().Contain("mario");
                all.Select(x => x.Id).Should().Contain("silverth");
                all.Select(x => x.Id).Should().NotContain(new[] { "empty1", "masterhand" });

                var excludeBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "silverth", "Silver" };
                var filtered = CharacterAltIdentity.ListParentChoices(fakeShell, excludeBatch);
                filtered.Select(x => x.Id).Should().Equal("mario");
            }
            finally
            {
                try { Directory.Delete(fakeShell, true); } catch { }
            }
        }

        [Fact]
        public void IsJunkDisplayName_Rejects_GameBanana_Hash_Suffix()
        {
            OneClickReceive.IsJunkDisplayName("standalone_version_7da86").Should().BeTrue();
            OneClickReceive.IsJunkDisplayName("Standalone Version").Should().BeTrue();
            OneClickReceive.IsJunkDisplayName("Silver").Should().BeFalse();
        }

        [Fact]
        public async Task Live_VoicesPlusFolder_And_Mod739660_DisplayNames_WhenEnvSet()
        {
            if (Environment.GetEnvironmentVariable("SSF2_TEST_LIVE_VERIFY") != "1")
                return;

            // 1. Voices Plus Drive folder must resolve to Compact zip (not .txt or Standard zip).
            var vpResolved = await HostUrlResolver.ResolveAsync(AlternateVoicesPlus.CompactFolderUrl);
            vpResolved.Should().Contain("1Gd79PadwqhFX6zeAIS9_YuhWfaNBZxsp");

            // 2. Mod 739660 SWFs must read "Silver" and "Shadow" via DoABC ReadDisplayName.
            var dl = await OneClickReceive.DownloadAsync("https://gamebanana.com/dl/1888302");
            try
            {
                var receipt = OneClickReceive.ClassifyArchive(dl);
                try
                {
                    var silver = receipt.Items.FirstOrDefault(i => i.FullPath.EndsWith("silverth.ssf", StringComparison.OrdinalIgnoreCase));
                    var shadow = receipt.Items.FirstOrDefault(i => i.FullPath.EndsWith("shadow.ssf", StringComparison.OrdinalIgnoreCase));
                    silver.Should().NotBeNull();
                    shadow.Should().NotBeNull();
                    ExpansionArtIdentity.ResolveFile(silver!.FullPath, silver.Id).DisplayName.Should().Be("Silver");
                    OneClickReceive.DefaultDisplayName(receipt, silver, "standalone_version_7da86").Should().Be("Silver");
                    OneClickReceive.DefaultDisplayName(receipt, shadow!, "standalone_version_7da86").Should().Be("Shadow");
                }
                finally { receipt.Cleanup(); }
            }
            finally
            {
                try { Directory.Delete(Path.GetDirectoryName(dl)!, true); } catch { }
            }
        }

        [Fact]
        public async Task Install_LocalPack_WhenEnvSet()
        {
            var pack = Environment.GetEnvironmentVariable("SSF2_TEST_LOCAL_PACK");
            var shellSrc = Environment.GetEnvironmentVariable("SSF2_TEST_SHELL_SRC");
            if (string.IsNullOrWhiteSpace(pack) || (!File.Exists(pack) && !Directory.Exists(pack))
                || string.IsNullOrWhiteSpace(shellSrc) || !Directory.Exists(shellSrc))
                return;

            var tempShell = Path.Combine(Path.GetTempPath(), "ssf2mm-localpack-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tempShell, "data", "misc"));
            File.Copy(
                Path.Combine(shellSrc, "data", "misc", "mappings.json"),
                Path.Combine(tempShell, "data", "misc", "mappings.json"));
            try
            {
                var res = await SandboxFmcPackService.InstallAsync(tempShell, pack);
                var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(tempShell);
                var charDirs = Directory.Exists(charRoot) ? Directory.GetDirectories(charRoot) : Array.Empty<string>();
                foreach (var d in charDirs)
                {
                    var cp = Path.Combine(d, "costumes.json");
                    var clen = File.Exists(cp) ? File.ReadAllText(cp).Trim().Length : 0;
                    Console.WriteLine($"[LOCAL_PACK] char={Path.GetFileName(d)} costumesLen={clen}");
                }
                Console.WriteLine($"[LOCAL_PACK] total chars={res.Characters} stages={res.Stages} alts={res.PlacedAlts.Count}");
                charDirs.Should().NotBeEmpty();
                charDirs.Any(d => File.Exists(Path.Combine(d, "costumes.json")) && File.ReadAllText(Path.Combine(d, "costumes.json")).Trim().Length > 2)
                    .Should().BeTrue();
            }
            finally
            {
                try { Directory.Delete(tempShell, true); } catch { }
            }
        }

        [Fact]
        public async Task Install_ProjectPs_WhenEnvSet()
        {
            var zip = Environment.GetEnvironmentVariable("SSF2_TEST_PROJECT_PS_ZIP");
            var shellSrc = Environment.GetEnvironmentVariable("SSF2_TEST_SHELL_SRC");
            if (string.IsNullOrWhiteSpace(zip) || !File.Exists(zip)
                || string.IsNullOrWhiteSpace(shellSrc) || !Directory.Exists(shellSrc))
                return;

            // 1. Verify live Google Drive folder peeking
            var folderUrl = "https://drive.google.com/drive/folders/1pcqcrQ2r8aHJynrT7w_DeeBjDcpRMaU1?usp=sharing";
            var resolved = await HostUrlResolver.ResolveAsync(folderUrl);
            resolved.Should().Contain("1pojNQzQvRP-QuaqRrsoxGSc_7y5A440C");

            // 2. Verify Project PS 5.1 detection + install into isolated temp shell
            SandboxFmcPackService.TryDetect(zip).Should().Be(SandboxFmcPackService.PackKind.FmcNineB);

            var tempShell = Path.Combine(Path.GetTempPath(), "ssf2mm-ps-e2e-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(tempShell, "data", "misc"));
            File.Copy(
                Path.Combine(shellSrc, "data", "misc", "mappings.json"),
                Path.Combine(tempShell, "data", "misc", "mappings.json"));
            try
            {
                var res = await SandboxFmcPackService.InstallAsync(tempShell, zip);

                var charRoot = ShellWorkspaceService.CharacterExpansionsDirectory(tempShell);
                var stageRoot = ShellWorkspaceService.StageExpansionsDirectory(tempShell);
                var charDirs = Directory.Exists(charRoot) ? Directory.GetDirectories(charRoot) : Array.Empty<string>();
                var stageDirs = Directory.Exists(stageRoot) ? Directory.GetDirectories(stageRoot) : Array.Empty<string>();
                var withCostumes = charDirs.Count(d =>
                {
                    var p = Path.Combine(d, "costumes.json");
                    return File.Exists(p) && File.ReadAllText(p).Trim().Length > 2;
                });

                Console.WriteLine($"[PS_E2E] chars={res.Characters} (dirs={charDirs.Length}, costumes={withCostumes}) stages={res.Stages} (dirs={stageDirs.Length}) songs={res.Songs} skipped={res.SkippedVanilla}");
                Console.WriteLine($"[PS_E2E] charNames={string.Join(", ", charDirs.Select(Path.GetFileName).OrderBy(x => x))}");
                Console.WriteLine($"[PS_E2E] stageNames={string.Join(", ", stageDirs.Select(Path.GetFileName).OrderBy(x => x))}");
                res.Characters.Should().BeGreaterThan(0);
                withCostumes.Should().BeGreaterThan(0);
            }
            finally
            {
                try { Directory.Delete(tempShell, true); } catch { }
            }
        }
    }
}
